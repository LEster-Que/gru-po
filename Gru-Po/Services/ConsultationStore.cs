using gru_po.Models;

namespace gru_po.Services
{
    // In-memory consultation records (no database). Data resets when the app restarts.
    public class ConsultationStore
    {
        private readonly List<Consultation> _consultations = new();
        private readonly object _lock = new();
        private int _nextId = 1;

        public List<Consultation> GetAll()
        {
            lock (_lock) return _consultations.OrderByDescending(c => c.ConsultationDate).ToList();
        }

        public Consultation? Get(int id)
        {
            lock (_lock) return _consultations.FirstOrDefault(c => c.Id == id);
        }

        public Consultation? GetByAppointment(int appointmentId)
        {
            lock (_lock) return _consultations.FirstOrDefault(c => c.AppointmentId == appointmentId);
        }

        public Consultation Add(Consultation consultation)
        {
            lock (_lock)
            {
                consultation.Id = _nextId++;
                consultation.CreatedAt = DateTime.Now;
                _consultations.Add(consultation);
                return consultation;
            }
        }

        public bool Update(int id, DateTime date, string diagnosis, string treatmentNotes)
        {
            lock (_lock)
            {
                var existing = _consultations.FirstOrDefault(c => c.Id == id);
                if (existing == null) return false;

                existing.ConsultationDate = date;
                existing.Diagnosis = diagnosis;
                existing.TreatmentNotes = treatmentNotes;
                return true;
            }
        }

        public bool AnyForPatient(int patientId)
        {
            lock (_lock) return _consultations.Any(c => c.PatientId == patientId);
        }

        public bool AnyForDoctor(int doctorId)
        {
            lock (_lock) return _consultations.Any(c => c.DoctorId == doctorId);
        }
    }
}
