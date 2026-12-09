using gru_po.Models;

namespace gru_po.Services
{
    // In-memory doctor list (no database). Data resets when the app restarts.
    public class DoctorStore
    {
        private readonly List<Doctor> _doctors = new();
        private readonly object _lock = new();
        private int _nextId = 1;

        public List<Doctor> GetAll()
        {
            lock (_lock) return _doctors.OrderBy(d => d.FullName).ToList();
        }

        public Doctor? Get(int id)
        {
            lock (_lock) return _doctors.FirstOrDefault(d => d.Id == id);
        }

        public Doctor Add(Doctor doctor)
        {
            lock (_lock)
            {
                doctor.Id = _nextId++;
                _doctors.Add(doctor);
                return doctor;
            }
        }

        // Updates the profile only; the schedule is changed with SetAvailability
        public bool Update(Doctor updated)
        {
            lock (_lock)
            {
                var existing = _doctors.FirstOrDefault(d => d.Id == updated.Id);
                if (existing == null) return false;

                existing.FullName = updated.FullName;
                existing.Specialization = updated.Specialization;
                existing.Phone = updated.Phone;
                existing.Email = updated.Email;
                existing.IsActive = updated.IsActive;
                return true;
            }
        }

        // Replaces the whole schedule with a new list
        public bool SetAvailability(int id, List<AvailabilitySlot> slots)
        {
            lock (_lock)
            {
                var existing = _doctors.FirstOrDefault(d => d.Id == id);
                if (existing == null) return false;

                existing.Availability = slots;
                return true;
            }
        }

        public bool Delete(int id)
        {
            lock (_lock) return _doctors.RemoveAll(d => d.Id == id) > 0;
        }
    }
}
