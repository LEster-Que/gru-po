using gru_po.Models;

namespace gru_po.Services
{
    // In-memory patient list (no database). Data resets when the app restarts.
    public class PatientStore
    {
        private readonly List<Patient> _patients = new();
        private readonly object _lock = new();
        private int _nextId = 1;

        public List<Patient> GetAll()
        {
            lock (_lock) return _patients.OrderBy(p => p.FullName).ToList();
        }

        public Patient? Get(int id)
        {
            lock (_lock) return _patients.FirstOrDefault(p => p.Id == id);
        }

        public Patient Add(Patient patient)
        {
            lock (_lock)
            {
                patient.Id = _nextId++;
                _patients.Add(patient);
                return patient;
            }
        }

        public bool Update(Patient updated)
        {
            lock (_lock)
            {
                var existing = _patients.FirstOrDefault(p => p.Id == updated.Id);
                if (existing == null) return false;

                existing.FullName = updated.FullName;
                existing.DateOfBirth = updated.DateOfBirth;
                existing.Gender = updated.Gender;
                existing.Phone = updated.Phone;
                existing.Address = updated.Address;
                existing.Notes = updated.Notes;
                return true;
            }
        }

        public bool Delete(int id)
        {
            lock (_lock) return _patients.RemoveAll(p => p.Id == id) > 0;
        }
    }
}
