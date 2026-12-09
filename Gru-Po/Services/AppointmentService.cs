using gru_po.Models;
using gru_po.Models.Requests;
using gru_po.Models.Responses;
using gru_po.Security;

namespace gru_po.Services
{
    // Appointment workflow
    //
    //   Patient requests                   -> Pending   (the patient can edit or cancel it while it is Pending)
    //   Doctor accepts / Admin approves    -> Approved
    //   Doctor declines / Admin cancels    -> Cancelled
    //   Doctor (or admin) completes        -> Completed (from Approved)
    //   Admin can also reschedule a Pending or Approved appointment
    //   (if the admin moves an Approved appointment to a different doctor, it goes back to Pending)
    public class AppointmentService
    {
        private readonly AppointmentStore _appointments;
        private readonly PatientStore _patients;
        private readonly DoctorStore _doctors;

        // Checking a time slot and saving must happen together,
        // otherwise two people could grab the same slot at the same moment.
        private readonly object _bookingLock = new();

        public AppointmentService(AppointmentStore appointments, PatientStore patients, DoctorStore doctors)
        {
            _appointments = appointments;
            _patients = patients;
            _doctors = doctors;
        }

        // ---------- viewing ----------

        // Admin sees all, a doctor sees their own schedule, a patient sees their own
        public List<AppointmentResponse> List(CurrentUser current, AppointmentQuery query)
        {
            return VisibleTo(current)
                .Where(a => query.Status == null || a.Status == query.Status)
                .Where(a => query.PatientId == null || a.PatientId == query.PatientId)
                .OrderBy(a => a.AppointmentDate)
                .Select(ToResponse)
                .ToList();
        }

        public Result<AppointmentResponse> Get(CurrentUser current, int id)
        {
            var appointment = _appointments.Get(id);
            if (appointment == null) return Result<AppointmentResponse>.NotFound("Appointment not found.");
            if (!CanView(current, appointment)) return Result<AppointmentResponse>.Forbidden("You cannot view this appointment.");

            return Result<AppointmentResponse>.Success(ToResponse(appointment));
        }

        // How many appointments are in each status (only the ones this person may see)
        public AppointmentSummaryResponse Summary(CurrentUser current)
        {
            var list = VisibleTo(current).ToList();
            int Count(AppointmentStatus s) => list.Count(a => a.Status == s);

            return new AppointmentSummaryResponse(
                Count(AppointmentStatus.Pending),
                Count(AppointmentStatus.Approved),
                Count(AppointmentStatus.Completed),
                Count(AppointmentStatus.Cancelled),
                list.Count);
        }

        // The free times a doctor has on a given day
        public Result<OpenSlotsResponse> GetOpenSlots(int doctorId, DateTime date)
        {
            var doctor = _doctors.Get(doctorId);
            if (doctor == null) return Result<OpenSlotsResponse>.NotFound("Doctor not found.");

            var open = new List<DateTime>();
            if (doctor.IsActive)
            {
                var length = TimeSpan.FromMinutes(AppointmentStore.SlotMinutes);
                foreach (var window in doctor.Availability.Where(w => w.Day == date.DayOfWeek))
                {
                    var time = window.StartTime.ToTimeSpan();
                    var end = window.EndTime.ToTimeSpan();
                    while (time + length <= end)
                    {
                        var slot = date.Date + time;
                        if (slot > DateTime.Now && !_appointments.IsSlotTaken(doctorId, slot))
                            open.Add(slot);
                        time += length;
                    }
                }
            }

            return Result<OpenSlotsResponse>.Success(new OpenSlotsResponse(doctor.Id, doctor.FullName, date.Date, open));
        }

        // ---------- patient: request and edit ----------

        public Result<AppointmentResponse> Request(CurrentUser current, AppointmentRequest request)
        {
            if (!current.IsPatient || current.PatientId is not int patientId)
                return Result<AppointmentResponse>.Forbidden("Only patients can request appointments.");

            var doctor = _doctors.Get(request.DoctorId ?? 0);
            if (doctor == null) return Result<AppointmentResponse>.NotFound("Doctor not found.");

            var date = request.AppointmentDate!.Value;

            lock (_bookingLock)
            {
                var slot = CheckSlot(doctor, date, excludeId: 0, patientId: patientId);
                if (!slot.Succeeded) return Result<AppointmentResponse>.From(slot);

                var appointment = _appointments.Add(new Appointment
                {
                    PatientId = patientId,
                    DoctorId = doctor.Id,
                    AppointmentDate = date,
                    Reason = request.Reason.Trim(),
                    Status = AppointmentStatus.Pending
                });
                return Result<AppointmentResponse>.Success(ToResponse(appointment));
            }
        }

        // A patient changes the doctor, time or reason of their own request, while it is still Pending
        public Result<AppointmentResponse> Edit(CurrentUser current, int id, AppointmentRequest request)
        {
            lock (_bookingLock)
            {
                var appointment = _appointments.Get(id);
                if (appointment == null) return Result<AppointmentResponse>.NotFound("Appointment not found.");
                if (!current.IsPatient || appointment.PatientId != current.PatientId)
                    return Result<AppointmentResponse>.Forbidden("You can only edit your own appointment requests.");
                if (appointment.Status != AppointmentStatus.Pending)
                    return Result<AppointmentResponse>.Conflict("Only Pending requests can be edited.");

                var doctor = _doctors.Get(request.DoctorId ?? 0);
                if (doctor == null) return Result<AppointmentResponse>.NotFound("Doctor not found.");

                var date = request.AppointmentDate!.Value;
                var slot = CheckSlot(doctor, date, excludeId: appointment.Id, patientId: appointment.PatientId);
                if (!slot.Succeeded) return Result<AppointmentResponse>.From(slot);

                _appointments.Update(id, doctor.Id, date, request.Reason.Trim());
                return Result<AppointmentResponse>.Success(ToResponse(appointment));
            }
        }

        // ---------- doctor / admin: respond to requests ----------

        // A doctor accepts their own Pending request, or an admin approves any Pending one
        public Result<AppointmentResponse> Approve(CurrentUser current, int id)
        {
            lock (_bookingLock)
            {
                var appointment = _appointments.Get(id);
                if (appointment == null) return Result<AppointmentResponse>.NotFound("Appointment not found.");
                if (!MayManage(current, appointment))
                    return Result<AppointmentResponse>.Forbidden("You can only respond to your own appointments.");
                if (appointment.Status != AppointmentStatus.Pending)
                    return Result<AppointmentResponse>.Conflict("Only Pending appointments can be approved.");

                _appointments.SetStatus(id, AppointmentStatus.Approved);
                return Result<AppointmentResponse>.Success(ToResponse(appointment));
            }
        }

        // Patient: cancel their own Pending request.  Doctor: decline their own Pending request.
        // Admin: cancel any Pending or Approved appointment.
        public Result<AppointmentResponse> Cancel(CurrentUser current, int id)
        {
            lock (_bookingLock)
            {
                var appointment = _appointments.Get(id);
                if (appointment == null) return Result<AppointmentResponse>.NotFound("Appointment not found.");
                if (!CanView(current, appointment))
                    return Result<AppointmentResponse>.Forbidden("You can only cancel your own appointments.");

                if (current.IsAdmin)
                {
                    if (appointment.Status != AppointmentStatus.Pending && appointment.Status != AppointmentStatus.Approved)
                        return Result<AppointmentResponse>.Conflict("Only Pending or Approved appointments can be cancelled.");
                }
                else if (appointment.Status != AppointmentStatus.Pending)
                {
                    return Result<AppointmentResponse>.Conflict("Only Pending requests can be cancelled or declined.");
                }

                _appointments.SetStatus(id, AppointmentStatus.Cancelled);
                return Result<AppointmentResponse>.Success(ToResponse(appointment));
            }
        }

        // A doctor completes their own Approved appointment, or an admin completes any Approved one
        public Result<AppointmentResponse> Complete(CurrentUser current, int id)
        {
            lock (_bookingLock)
            {
                var appointment = _appointments.Get(id);
                if (appointment == null) return Result<AppointmentResponse>.NotFound("Appointment not found.");
                if (!MayManage(current, appointment))
                    return Result<AppointmentResponse>.Forbidden("You can only complete your own appointments.");
                if (appointment.Status != AppointmentStatus.Approved)
                    return Result<AppointmentResponse>.Conflict("Only Approved appointments can be completed.");

                _appointments.SetStatus(id, AppointmentStatus.Completed);
                return Result<AppointmentResponse>.Success(ToResponse(appointment));
            }
        }

        // ---------- admin: reschedule ----------

        public Result<AppointmentResponse> Reschedule(int id, RescheduleRequest request)
        {
            lock (_bookingLock)
            {
                var appointment = _appointments.Get(id);
                if (appointment == null) return Result<AppointmentResponse>.NotFound("Appointment not found.");
                if (appointment.Status != AppointmentStatus.Pending && appointment.Status != AppointmentStatus.Approved)
                    return Result<AppointmentResponse>.Conflict("Only Pending or Approved appointments can be rescheduled.");

                var doctor = _doctors.Get(request.DoctorId ?? appointment.DoctorId);
                if (doctor == null) return Result<AppointmentResponse>.NotFound("Doctor not found.");

                var newDate = request.AppointmentDate!.Value;
                var slot = CheckSlot(doctor, newDate, excludeId: appointment.Id, patientId: appointment.PatientId);
                if (!slot.Succeeded) return Result<AppointmentResponse>.From(slot);

                // Work this out BEFORE Update, because Update changes appointment.DoctorId
                var doctorChanged = doctor.Id != appointment.DoctorId;

                _appointments.Update(id, doctor.Id, newDate, appointment.Reason);

                // The new doctor never agreed to this visit, so they have to accept it
                if (doctorChanged && appointment.Status == AppointmentStatus.Approved)
                    _appointments.SetStatus(id, AppointmentStatus.Pending);

                return Result<AppointmentResponse>.Success(ToResponse(appointment));
            }
        }

        // Called when a consultation is recorded: the visit happened, so the appointment is done
        public void MarkCompletedIfApproved(int appointmentId)
        {
            lock (_bookingLock)
            {
                var appointment = _appointments.Get(appointmentId);
                if (appointment?.Status == AppointmentStatus.Approved)
                    _appointments.SetStatus(appointmentId, AppointmentStatus.Completed);
            }
        }

        // ---------- helpers ----------

        // The rules a requested time must pass
        private Result CheckSlot(Doctor doctor, DateTime date, int excludeId, int patientId)
        {
            if (!doctor.IsActive)
                return Result.Invalid($"{doctor.FullName} is not accepting appointments right now.");

            if (date <= DateTime.Now)
                return Result.Invalid("The appointment must be in the future.");

            var length = TimeSpan.FromMinutes(AppointmentStore.SlotMinutes);
            var timeOfDay = date.TimeOfDay;

            // Find the schedule window this time falls inside
            var window = doctor.Availability.FirstOrDefault(w =>
                w.Day == date.DayOfWeek &&
                w.StartTime.ToTimeSpan() <= timeOfDay &&
                timeOfDay + length <= w.EndTime.ToTimeSpan());
            if (window == null)
                return Result.Invalid($"{doctor.FullName} is not available on {date.DayOfWeek} at {date:h:mm tt}.");

            // The time must land exactly on a slot (e.g. 9:00, 9:30, 10:00), the same ones GetOpenSlots offers
            var offset = timeOfDay - window.StartTime.ToTimeSpan();
            if (offset.Ticks % length.Ticks != 0)
                return Result.Invalid($"Appointments start every {AppointmentStore.SlotMinutes} minutes, beginning at {window.StartTime:h:mm tt}.");

            // The doctor must be free
            if (_appointments.IsSlotTaken(doctor.Id, date, excludeId))
                return Result.Conflict($"{doctor.FullName} already has an appointment within {AppointmentStore.SlotMinutes} minutes of that time.");

            // The patient must be free too (they can't be at two doctors at once)
            if (_appointments.PatientHasConflict(patientId, date, excludeId))
                return Result.Conflict($"The patient already has another appointment within {AppointmentStore.SlotMinutes} minutes of that time.");

            return Result.Success();
        }

        // Admins manage any appointment; a doctor only their own
        private static bool MayManage(CurrentUser current, Appointment a) =>
            current.IsAdmin || (current.IsDoctor && a.DoctorId == current.DoctorId);

        private IEnumerable<Appointment> VisibleTo(CurrentUser current) =>
            _appointments.GetAll().Where(a => CanView(current, a));

        private static bool CanView(CurrentUser current, Appointment a) => current.Role switch
        {
            UserRole.Admin => true,
            UserRole.Doctor => a.DoctorId == current.DoctorId,
            UserRole.Patient => a.PatientId == current.PatientId,
            _ => false
        };

        private AppointmentResponse ToResponse(Appointment a)
        {
            var patient = _patients.Get(a.PatientId);
            var doctor = _doctors.Get(a.DoctorId);
            return new AppointmentResponse(
                a.Id,
                a.PatientId,
                patient?.FullName ?? "(deleted patient)",
                a.DoctorId,
                doctor?.FullName ?? "(deleted doctor)",
                doctor?.Specialization,
                a.AppointmentDate,
                a.Reason,
                a.Status,
                a.CreatedAt,
                a.UpdatedAt);
        }
    }
}