using gru_po.Models;
using MySqlConnector;

namespace gru_po.Services
{
    public class AppointmentStore
    {
        // Two active appointments for the same doctor must be at least this far apart
        public const int SlotMinutes = 30;

        private readonly ClinicDb? _db;
        private readonly List<Appointment> _appointments = new();
        private readonly object _lock = new();
        private int _nextId = 1;

        public AppointmentStore(ClinicDb? db = null)
        {
            _db = db;
        }

        public List<Appointment> GetAll()
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"SELECT appointment_id, patient_id, doctor_id, appointment_date, reason, status, created_at, updated_at
                      FROM appointments ORDER BY appointment_date;", conn);
                using var reader = cmd.ExecuteReader();
                var list = new List<Appointment>();
                while (reader.Read()) list.Add(ReadAppointment(reader));
                return list;
            }

            lock (_lock) return _appointments.OrderBy(a => a.AppointmentDate).ToList();
        }

        public Appointment? Get(int id)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"SELECT appointment_id, patient_id, doctor_id, appointment_date, reason, status, created_at, updated_at
                      FROM appointments WHERE appointment_id = @id LIMIT 1;", conn);
                cmd.Parameters.AddWithValue("@id", id);
                using var reader = cmd.ExecuteReader();
                return reader.Read() ? ReadAppointment(reader) : null;
            }

            lock (_lock) return _appointments.FirstOrDefault(a => a.Id == id);
        }

        public Appointment Add(Appointment appointment)
        {
            if (_db is { IsEnabled: true })
            {
                appointment.CreatedAt = DateTime.Now;
                appointment.UpdatedAt = appointment.CreatedAt;

                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"INSERT INTO appointments (patient_id, doctor_id, appointment_date, reason, status, created_at, updated_at)
                      VALUES (@patientId, @doctorId, @date, @reason, @status, @createdAt, @updatedAt);
                      SELECT LAST_INSERT_ID();", conn);
                cmd.Parameters.AddWithValue("@patientId", appointment.PatientId);
                cmd.Parameters.AddWithValue("@doctorId", appointment.DoctorId);
                cmd.Parameters.AddWithValue("@date", appointment.AppointmentDate);
                cmd.Parameters.AddWithValue("@reason", appointment.Reason);
                cmd.Parameters.AddWithValue("@status", appointment.Status.ToString());
                cmd.Parameters.AddWithValue("@createdAt", appointment.CreatedAt);
                cmd.Parameters.AddWithValue("@updatedAt", appointment.UpdatedAt);
                appointment.Id = Convert.ToInt32(cmd.ExecuteScalar());
                return appointment;
            }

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
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"UPDATE appointments SET status = @status, updated_at = @updatedAt WHERE appointment_id = @id;", conn);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.Parameters.AddWithValue("@status", status.ToString());
                cmd.Parameters.AddWithValue("@updatedAt", DateTime.Now);
                return cmd.ExecuteNonQuery() > 0;
            }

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
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"UPDATE appointments
                      SET doctor_id = @doctorId, appointment_date = @date, reason = @reason, updated_at = @updatedAt
                      WHERE appointment_id = @id;", conn);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.Parameters.AddWithValue("@doctorId", doctorId);
                cmd.Parameters.AddWithValue("@date", date);
                cmd.Parameters.AddWithValue("@reason", reason);
                cmd.Parameters.AddWithValue("@updatedAt", DateTime.Now);
                return cmd.ExecuteNonQuery() > 0;
            }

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
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand("DELETE FROM appointments WHERE patient_id = @patientId;", conn);
                cmd.Parameters.AddWithValue("@patientId", patientId);
                cmd.ExecuteNonQuery();
                return;
            }

            lock (_lock) _appointments.RemoveAll(a => a.PatientId == patientId);
        }

        public bool AnyForDoctor(int doctorId)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand("SELECT 1 FROM appointments WHERE doctor_id = @doctorId LIMIT 1;", conn);
                cmd.Parameters.AddWithValue("@doctorId", doctorId);
                return cmd.ExecuteScalar() != null;
            }

            lock (_lock) return _appointments.Any(a => a.DoctorId == doctorId);
        }

        // A doctor's "assigned" patients are the ones with a non-cancelled appointment with them
        public HashSet<int> PatientIdsForDoctor(int doctorId)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"SELECT DISTINCT patient_id FROM appointments
                      WHERE doctor_id = @doctorId AND status <> 'Cancelled';", conn);
                cmd.Parameters.AddWithValue("@doctorId", doctorId);
                using var reader = cmd.ExecuteReader();
                var set = new HashSet<int>();
                while (reader.Read()) set.Add(reader.GetInt32("patient_id"));
                return set;
            }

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
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"SELECT 1 FROM appointments
                      WHERE appointment_id <> @excludeId
                        AND doctor_id = @doctorId
                        AND status IN ('Pending', 'Approved')
                        AND ABS(TIMESTAMPDIFF(SECOND, appointment_date, @date)) < @seconds
                      LIMIT 1;", conn);
                cmd.Parameters.AddWithValue("@excludeId", excludeId);
                cmd.Parameters.AddWithValue("@doctorId", doctorId);
                cmd.Parameters.AddWithValue("@date", date);
                cmd.Parameters.AddWithValue("@seconds", SlotMinutes * 60);
                return cmd.ExecuteScalar() != null;
            }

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
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"SELECT 1 FROM appointments
                      WHERE appointment_id <> @excludeId
                        AND patient_id = @patientId
                        AND status IN ('Pending', 'Approved')
                        AND ABS(TIMESTAMPDIFF(SECOND, appointment_date, @date)) < @seconds
                      LIMIT 1;", conn);
                cmd.Parameters.AddWithValue("@excludeId", excludeId);
                cmd.Parameters.AddWithValue("@patientId", patientId);
                cmd.Parameters.AddWithValue("@date", date);
                cmd.Parameters.AddWithValue("@seconds", SlotMinutes * 60);
                return cmd.ExecuteScalar() != null;
            }

            lock (_lock)
                return _appointments.Any(a =>
                    a.Id != excludeId &&
                    a.PatientId == patientId &&
                    (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved) &&
                    Math.Abs((a.AppointmentDate - date).TotalMinutes) < SlotMinutes);
        }

        private static Appointment ReadAppointment(MySqlDataReader reader) => new()
        {
            Id = reader.GetInt32("appointment_id"),
            PatientId = reader.GetInt32("patient_id"),
            DoctorId = reader.GetInt32("doctor_id"),
            AppointmentDate = reader.GetDateTime("appointment_date"),
            Reason = reader.GetString("reason"),
            Status = Enum.Parse<AppointmentStatus>(reader.GetString("status")),
            CreatedAt = reader.GetDateTime("created_at"),
            UpdatedAt = reader.GetDateTime("updated_at")
        };
    }
}
