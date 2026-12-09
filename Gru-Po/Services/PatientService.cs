using gru_po.Models;
using gru_po.Models.Requests;
using gru_po.Security;

namespace gru_po.Services
{
    // Patient records.
    //   Admin   : add, update, view, delete any patient
    //   Doctor  : view only the patients assigned to them (patients with an appointment with that doctor)
    //   Patient : view and update their own record
    public class PatientService
    {
        private readonly PatientStore _patients;
        private readonly AppointmentStore _appointments;
        private readonly ConsultationStore _consultations;
        private readonly UserStore _users;

        public PatientService(PatientStore patients, AppointmentStore appointments, ConsultationStore consultations, UserStore users)
        {
            _patients = patients;
            _appointments = appointments;
            _consultations = consultations;
            _users = users;
        }

        // The patients this person may see, optionally filtered by name or phone
        public List<Patient> Search(CurrentUser current, string? search)
        {
            IEnumerable<Patient> list = _patients.GetAll();

            if (current.IsDoctor)
            {
                var assigned = _appointments.PatientIdsForDoctor(current.DoctorId ?? 0);
                list = list.Where(p => assigned.Contains(p.Id));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                list = list.Where(p =>
                    p.FullName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    p.Phone.Contains(search, StringComparison.OrdinalIgnoreCase));
            }
            return list.ToList();
        }

        public Result<Patient> Get(CurrentUser current, int id)
        {
            var patient = _patients.Get(id);
            if (patient == null) return Result<Patient>.NotFound("Patient not found.");

            if (current.IsDoctor && !_appointments.IsAssigned(current.DoctorId ?? 0, id))
                return Result<Patient>.Forbidden("This patient is not assigned to you.");
            if (current.IsPatient && current.PatientId != id)
                return Result<Patient>.Forbidden("You can only view your own record.");

            return Result<Patient>.Success(patient);
        }

        public Result<Patient> Create(PatientRequest request)
        {
            if (request.DateOfBirth!.Value.Date > DateTime.Today)
                return Result<Patient>.Invalid("Date of birth cannot be in the future.");

            return Result<Patient>.Success(_patients.Add(ToPatient(request)));
        }

        public Result<Patient> Update(int id, PatientRequest request)
        {
            if (request.DateOfBirth!.Value.Date > DateTime.Today)
                return Result<Patient>.Invalid("Date of birth cannot be in the future.");

            var patient = ToPatient(request);
            patient.Id = id;
            if (!_patients.Update(patient)) return Result<Patient>.NotFound("Patient not found.");

            _users.RenameByPatientId(id, patient.FullName);
            return Result<Patient>.Success(_patients.Get(id)!);
        }

        public Result Delete(int id)
        {
            if (_patients.Get(id) == null) return Result.NotFound("Patient not found.");

            // Consultation records are kept, so a patient who has any cannot be deleted
            if (_consultations.AnyForPatient(id))
                return Result.Conflict("This patient has consultation records, which are kept, so the patient cannot be deleted.");

            _appointments.DeleteByPatient(id);   // their appointments go too
            _users.DeleteByPatientId(id);        // and their login
            _patients.Delete(id);
            return Result.Success();
        }

        private static Patient ToPatient(PatientRequest request) => new()
        {
            FullName = request.FullName.Trim(),
            DateOfBirth = request.DateOfBirth!.Value,
            Gender = request.Gender,
            Phone = request.Phone.Trim(),
            Address = request.Address?.Trim(),
            Notes = request.Notes?.Trim()
        };
    }
}
