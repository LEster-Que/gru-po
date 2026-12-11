using gru_po.Models;

namespace gru_po.Services
{
    // In-memory appointment list (no database). Data resets when the app restarts.
    public class AppointmentStore
    {
        // Two active appointments for the same doctor must be at least this far apart
        public const int SlotMinutes = 30;

        private readonly List<Appointment> _appointments = new();
        private readonly object _lock = new();
        private int _nextId = 1;

        public List<Appointment> GetAll()
        {
            lock (_lock) return _appointments.OrderBy(a => a.AppointmentDate).ToList();
        }

        public Appointment? Get(int id)
        {
            lock (_lock) return _appointments.FirstOrDefault(a => a.Id == id);
        }

        public Appointment Add(Appointment appointment)
        {
            lock (_lock)
            {
                appointment.Id = _nextId++;
                appointment.CreatedAt = DateTime.Now;
                appointment.UpdatedAt = appointment.CreatedAt;
                _appointments.Add(appointment);
                return appointment;
            }
        }

        public bool SetStatus(int id, AppointmentStatus status)
        {
            lock (_lock)
            {
                var appointment = _appointments.FirstOrDefault(a => a.Id == id);
                if (appointment == null) return false;

                appointment.Status = status;
                appointment.UpdatedAt = DateTime.Now;
                return true;
            }
        }

        // Change the doctor, time and reason (used when a patient edits a Pending request, or an admin reschedules)
        public bool Update(int id, int doctorId, DateTime date, string reason)
        {
            lock (_lock)
            {
                var appointment = _appointments.FirstOrDefault(a => a.Id == id);
                if (appointment == null) return false;

                appointment.DoctorId = doctorId;
                appointment.AppointmentDate = date;
                appointment.Reason = reason;
                appointment.UpdatedAt = DateTime.Now;
                return true;
            }
        }

        public void DeleteByPatient(int patientId)
        {
            lock (_lock) _appointments.RemoveAll(a => a.PatientId == patientId);
        }

        public bool AnyForDoctor(int doctorId)
        {
            lock (_lock) return _appointments.Any(a => a.DoctorId == doctorId);
        }

        // A doctor's "assigned" patients are the ones with an Approved or Completed appointment with them
        public HashSet<int> PatientIdsForDoctor(int doctorId)
        {
            lock (_lock)
                return _appointments
                    .Where(a => a.DoctorId == doctorId && a.Status != AppointmentStatus.Cancelled)
                    .Select(a => a.PatientId)
                    .ToHashSet();
        }

        public bool IsAssigned(int doctorId, int patientId) => PatientIdsForDoctor(doctorId).Contains(patientId);

        // Pending and Approved appointments hold a time slot; Completed and Cancelled ones don't.
        // excludeId lets an appointment ignore itself while it is being rescheduled.
        public bool IsSlotTaken(int doctorId, DateTime date, int excludeId = 0)
        {
            lock (_lock)
                return _appointments.Any(a =>
                    a.Id != excludeId &&
                    a.DoctorId == doctorId &&
                    (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved) &&
                    Math.Abs((a.AppointmentDate - date).TotalMinutes) < SlotMinutes);
        }

        // True if this patient already has a Pending/Approved appointment (with any doctor) around that time
        public bool PatientHasConflict(int patientId, DateTime date, int excludeId = 0)
        {
            lock (_lock)
                return _appointments.Any(a =>
                    a.Id != excludeId &&
                    a.PatientId == patientId &&
                    (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved) &&
                    Math.Abs((a.AppointmentDate - date).TotalMinutes) < SlotMinutes);
        }
    }
}
