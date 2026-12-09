using gru_po.Models;
using gru_po.Models.Requests;

namespace gru_po.Services
{
    // Doctor profiles, specializations and availability schedules. Only admins change them.
    public class DoctorService
    {
        private readonly DoctorStore _doctors;
        private readonly AppointmentStore _appointments;
        private readonly ConsultationStore _consultations;
        private readonly UserStore _users;

        public DoctorService(DoctorStore doctors, AppointmentStore appointments, ConsultationStore consultations, UserStore users)
        {
            _doctors = doctors;
            _appointments = appointments;
            _consultations = consultations;
            _users = users;
        }

        public List<Doctor> GetAll(string? specialization, bool activeOnly)
        {
            IEnumerable<Doctor> list = _doctors.GetAll();
            if (!string.IsNullOrWhiteSpace(specialization))
                list = list.Where(d => d.Specialization.Contains(specialization, StringComparison.OrdinalIgnoreCase));
            if (activeOnly)
                list = list.Where(d => d.IsActive);
            return list.ToList();
        }

        public Result<Doctor> Get(int id)
        {
            var doctor = _doctors.Get(id);
            return doctor == null
                ? Result<Doctor>.NotFound("Doctor not found.")
                : Result<Doctor>.Success(doctor);
        }

        // Adds the doctor profile AND the doctor's login
        public Result<Doctor> Create(CreateDoctorRequest request)
        {
            var email = request.Email.Trim();
            var doctor = _doctors.Add(new Doctor
            {
                FullName = request.FullName.Trim(),
                Specialization = request.Specialization.Trim(),
                Phone = request.Phone.Trim(),
                Email = email,
                IsActive = request.IsActive
            });

            var user = _users.Create(doctor.FullName, email, request.Password, UserRole.Doctor, doctorId: doctor.Id);
            if (user == null)
            {
                _doctors.Delete(doctor.Id);   // undo, the email was taken
                return Result<Doctor>.Conflict("That email is already registered.");
            }

            return Result<Doctor>.Success(doctor);
        }

        public Result<Doctor> Update(int id, DoctorRequest request)
        {
            var existing = _doctors.Get(id);
            if (existing == null) return Result<Doctor>.NotFound("Doctor not found.");

            _doctors.Update(new Doctor
            {
                Id = id,
                FullName = request.FullName.Trim(),
                Specialization = request.Specialization.Trim(),
                Phone = request.Phone.Trim(),
                Email = existing.Email,   // the login email is not changed here
                IsActive = request.IsActive
            });
            _users.RenameByDoctorId(id, request.FullName.Trim());

            return Result<Doctor>.Success(_doctors.Get(id)!);
        }

        // Replaces the whole weekly schedule
        public Result<Doctor> SetAvailability(int id, List<AvailabilitySlotRequest> requests)
        {
            if (_doctors.Get(id) == null) return Result<Doctor>.NotFound("Doctor not found.");

            var slots = BuildSlots(requests);
            if (!slots.Succeeded) return Result<Doctor>.From(slots);

            _doctors.SetAvailability(id, slots.Value!);
            return Result<Doctor>.Success(_doctors.Get(id)!);
        }

        public Result Delete(int id)
        {
            if (_doctors.Get(id) == null) return Result.NotFound("Doctor not found.");

            if (_appointments.AnyForDoctor(id) || _consultations.AnyForDoctor(id))
                return Result.Conflict("This doctor has appointments or consultation records. Untick \"Accepting new appointments\" instead of deleting.");

            _users.DeleteByDoctorId(id);   // their login goes too
            _doctors.Delete(id);
            return Result.Success();
        }

        // Checks the schedule makes sense, then converts it into stored slots
        private static Result<List<AvailabilitySlot>> BuildSlots(List<AvailabilitySlotRequest> requests)
        {
            var slots = new List<AvailabilitySlot>();
            foreach (var r in requests)
            {
                if (r.Day == null || r.StartTime == null || r.EndTime == null)
                    return Result<List<AvailabilitySlot>>.Invalid("Every schedule entry needs a day, a start time and an end time.");
                if (r.EndTime <= r.StartTime)
                    return Result<List<AvailabilitySlot>>.Invalid($"On {r.Day}, the end time must be after the start time.");

                slots.Add(new AvailabilitySlot { Day = r.Day.Value, StartTime = r.StartTime.Value, EndTime = r.EndTime.Value });
            }

            // Two windows on the same day must not overlap
            foreach (var day in slots.GroupBy(s => s.Day))
            {
                var ordered = day.OrderBy(s => s.StartTime).ToList();
                for (var i = 1; i < ordered.Count; i++)
                {
                    if (ordered[i].StartTime < ordered[i - 1].EndTime)
                        return Result<List<AvailabilitySlot>>.Invalid($"The {day.Key} schedule has overlapping times.");
                }
            }

            return Result<List<AvailabilitySlot>>.Success(slots.OrderBy(s => s.Day).ThenBy(s => s.StartTime).ToList());
        }
    }
}
