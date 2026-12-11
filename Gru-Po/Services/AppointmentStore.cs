using System.Data.Common;
using gru_po.Models;

namespace gru_po.Services
{
    // Appointments, saved in the MySQL "appointments" table.
    public class AppointmentStore
    {
        // Two active appointments for the same doctor must be at least this far apart
        public const int SlotMinutes = 30;

        private const string Columns =
            "appointment_id, patient_id, doctor_id, appointment_date, reason, status, created_at, updated_at";
        private readonly Db _db;

        public AppointmentStore(Db db) => _db = db;

        public List<Appointment> GetAll() =>
            _db.Query($"SELECT {Columns} FROM appointments ORDER BY appointment_date", Map);

        public Appointment? Get(int id) =>
            _db.Query($"SELECT {Columns} FROM appointments WHERE appointment_id = @id", Map, ("@id", id))
               .FirstOrDefault();

        public Appointment Add(Appointment appointment)
        {
            var now = DateTime.Now;
            appointment.Id = (int)_db.Insert(
                @"INSERT INTO appointments (patient_id, doctor_id, appointment_date, reason, status, created_at, updated_at)
                  VALUES (@patient, @doctor, @date, @reason, @status, @now, @now)",
                ("@patient", appointment.PatientId), ("@doctor", appointment.DoctorId),
                ("@date", appointment.AppointmentDate), ("@reason", appointment.Reason),
                ("@status", appointment.Status.ToString()), ("@now", now));
            appointment.CreatedAt = now;
            appointment.UpdatedAt = now;
            return appointment;
        }

        public bool SetStatus(int id, AppointmentStatus status) =>
            _db.Execute(
                "UPDATE appointments SET status = @status, updated_at = @now WHERE appointment_id = @id",
                ("@id", id), ("@status", status.ToString()), ("@now", DateTime.Now)) > 0;

        // Change the doctor, time and reason (used when a patient edits a Pending request, or an admin reschedules)
        public bool Update(int id, int doctorId, DateTime date, string reason) =>
            _db.Execute(
                @"UPDATE appointments SET doctor_id = @doctor, appointment_date = @date, reason = @reason, updated_at = @now
                  WHERE appointment_id = @id",
                ("@id", id), ("@doctor", doctorId), ("@date", date), ("@reason", reason), ("@now", DateTime.Now)) > 0;

        public void DeleteByPatient(int patientId) =>
            _db.Execute("DELETE FROM appointments WHERE patient_id = @id", ("@id", patientId));

        public bool AnyForDoctor(int doctorId) =>
            _db.Exists("SELECT 1 FROM appointments WHERE doctor_id = @id LIMIT 1", ("@id", doctorId));

        // A doctor's "assigned" patients are the ones with a Pending, Approved or Completed appointment with them
        public HashSet<int> PatientIdsForDoctor(int doctorId) =>
            _db.Query(
                "SELECT DISTINCT patient_id FROM appointments WHERE doctor_id = @id AND status <> 'Cancelled'",
                r => r.Get<int>("patient_id"), ("@id", doctorId)).ToHashSet();

        public bool IsAssigned(int doctorId, int patientId) => PatientIdsForDoctor(doctorId).Contains(patientId);

        // Pending and Approved appointments hold a time slot; Completed and Cancelled ones don't.
        // excludeId lets an appointment ignore itself while it is being rescheduled.
        public bool IsSlotTaken(int doctorId, DateTime date, int excludeId = 0) =>
            _db.Exists(
                @"SELECT 1 FROM appointments
                  WHERE appointment_id <> @exclude AND doctor_id = @doctor
                    AND status IN ('Pending', 'Approved')
                    AND appointment_date > @from AND appointment_date < @to
                  LIMIT 1",
                ("@exclude", excludeId), ("@doctor", doctorId),
                ("@from", date.AddMinutes(-SlotMinutes)), ("@to", date.AddMinutes(SlotMinutes)));

        // True if this patient already has a Pending/Approved appointment (with any doctor) around that time
        public bool PatientHasConflict(int patientId, DateTime date, int excludeId = 0) =>
            _db.Exists(
                @"SELECT 1 FROM appointments
                  WHERE appointment_id <> @exclude AND patient_id = @patient
                    AND status IN ('Pending', 'Approved')
                    AND appointment_date > @from AND appointment_date < @to
                  LIMIT 1",
                ("@exclude", excludeId), ("@patient", patientId),
                ("@from", date.AddMinutes(-SlotMinutes)), ("@to", date.AddMinutes(SlotMinutes)));

        private static Appointment Map(DbDataReader r) => new()
        {
            Id = r.Get<int>("appointment_id"),
            PatientId = r.Get<int>("patient_id"),
            DoctorId = r.Get<int>("doctor_id"),
            AppointmentDate = r.GetDateTime(r.GetOrdinal("appointment_date")),
            Reason = r.GetString(r.GetOrdinal("reason")),
            Status = r.GetEnum<AppointmentStatus>("status"),
            CreatedAt = r.GetDateTime(r.GetOrdinal("created_at")),
            UpdatedAt = r.GetDateTime(r.GetOrdinal("updated_at"))
        };
    }
}
