using gru_po.Models;
using gru_po.Models.Requests;
using gru_po.Models.Responses;
using gru_po.Security;

namespace gru_po.Services
{
    // Consultation records (date, diagnosis, treatment notes)
    //   Doctor  : create and edit records for their own appointments, and view their own records
    //   Patient : view their own records (their history)
    //   Admin   : view all records (the consultation log)
    // Records are never deleted.
    public class ConsultationService
    {
        private readonly ConsultationStore _consultations;
        private readonly PatientStore _patients;
        private readonly DoctorStore _doctors;
        private readonly AppointmentStore _appointments;
        private readonly AppointmentService _appointmentService;

        public ConsultationService(
            ConsultationStore consultations,
            PatientStore patients,
            DoctorStore doctors,
            AppointmentStore appointments,
            AppointmentService appointmentService)
        {
            _consultations = consultations;
            _patients = patients;
            _doctors = doctors;
            _appointments = appointments;
            _appointmentService = appointmentService;
        }

        // The records this person may see, newest first. Optional: only one patient's records.
        public List<ConsultationResponse> List(CurrentUser current, int? patientId)
        {
            return _consultations.GetAll()
                .Where(c => CanView(current, c))
                .Where(c => patientId == null || c.PatientId == patientId)
                .Select(ToResponse)
                .ToList();
        }

        public Result<ConsultationResponse> Get(CurrentUser current, int id)
        {
            var consultation = _consultations.Get(id);
            if (consultation == null) return Result<ConsultationResponse>.NotFound("Consultation record not found.");
            if (!CanView(current, consultation)) return Result<ConsultationResponse>.Forbidden("You cannot view this consultation record.");

            return Result<ConsultationResponse>.Success(ToResponse(consultation));
        }

        // A doctor records the consultation for one of their own appointments
        public Result<ConsultationResponse> Create(CurrentUser current, ConsultationRequest request)
        {
            if (!current.IsDoctor || current.DoctorId is not int doctorId)
                return Result<ConsultationResponse>.Forbidden("Only doctors can record consultations.");

            var appointmentId = request.AppointmentId!.Value;
            var appointment = _appointments.Get(appointmentId);
            if (appointment == null)
                return Result<ConsultationResponse>.NotFound("Appointment not found.");
            if (appointment.DoctorId != doctorId)
                return Result<ConsultationResponse>.Forbidden("You can only record consultations for your own appointments.");
            if (appointment.Status != AppointmentStatus.Approved && appointment.Status != AppointmentStatus.Completed)
                return Result<ConsultationResponse>.Invalid("The appointment must be Approved before a consultation is recorded.");
            if (appointment.AppointmentDate.Date > DateTime.Today)
                return Result<ConsultationResponse>.Invalid("This appointment hasn't happened yet. You can record the consultation on the day of the visit.");
            if (_consultations.GetByAppointment(appointmentId) != null)
                return Result<ConsultationResponse>.Conflict("This appointment already has a consultation record. Edit that one instead.");

            var date = request.ConsultationDate ?? DateTime.Now;
            if (date > DateTime.Now.AddMinutes(5))
                return Result<ConsultationResponse>.Invalid("The consultation date cannot be in the future.");

            var consultation = _consultations.Add(new Consultation
            {
                PatientId = appointment.PatientId,
                DoctorId = doctorId,
                AppointmentId = appointmentId,
                ConsultationDate = date,
                Diagnosis = request.Diagnosis.Trim(),
                TreatmentNotes = request.TreatmentNotes.Trim()
            });

            _appointmentService.MarkCompletedIfApproved(appointmentId);   // the visit happened
            return Result<ConsultationResponse>.Success(ToResponse(consultation));
        }

        // Only the doctor who wrote the record can change it
        public Result<ConsultationResponse> Update(CurrentUser current, int id, ConsultationUpdateRequest request)
        {
            var consultation = _consultations.Get(id);
            if (consultation == null) return Result<ConsultationResponse>.NotFound("Consultation record not found.");
            if (!current.IsDoctor || consultation.DoctorId != current.DoctorId)
                return Result<ConsultationResponse>.Forbidden("Only the doctor who wrote this record can edit it.");

            var date = request.ConsultationDate ?? consultation.ConsultationDate;
            if (date > DateTime.Now.AddMinutes(5))
                return Result<ConsultationResponse>.Invalid("The consultation date cannot be in the future.");

            _consultations.Update(id, date, request.Diagnosis.Trim(), request.TreatmentNotes.Trim());
            return Result<ConsultationResponse>.Success(ToResponse(consultation));
        }

        private static bool CanView(CurrentUser current, Consultation c) => current.Role switch
        {
            UserRole.Admin => true,
            UserRole.Doctor => c.DoctorId == current.DoctorId,
            UserRole.Patient => c.PatientId == current.PatientId,
            _ => false
        };

        private ConsultationResponse ToResponse(Consultation c) => new(
            c.Id,
            c.PatientId,
            _patients.Get(c.PatientId)?.FullName ?? "(deleted patient)",
            c.DoctorId,
            _doctors.Get(c.DoctorId)?.FullName ?? "(deleted doctor)",
            c.AppointmentId,
            c.ConsultationDate,
            c.Diagnosis,
            c.TreatmentNotes,
            c.CreatedAt);
    }
}
