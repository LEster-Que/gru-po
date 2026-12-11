using System.Data.Common;
using gru_po.Models;

namespace gru_po.Services
{
    // Consultation records, saved in the MySQL "consultations" table.
    public class ConsultationStore
    {
        private const string Columns =
            "consultation_id, patient_id, doctor_id, appointment_id, consultation_date, diagnosis, treatment_notes, created_at";
        private readonly Db _db;

        public ConsultationStore(Db db) => _db = db;

        public List<Consultation> GetAll() =>
            _db.Query($"SELECT {Columns} FROM consultations ORDER BY consultation_date DESC", Map);

        public Consultation? Get(int id) =>
            _db.Query($"SELECT {Columns} FROM consultations WHERE consultation_id = @id", Map, ("@id", id))
               .FirstOrDefault();

        public Consultation? GetByAppointment(int appointmentId) =>
            _db.Query($"SELECT {Columns} FROM consultations WHERE appointment_id = @id", Map, ("@id", appointmentId))
               .FirstOrDefault();

        public Consultation Add(Consultation consultation)
        {
            var now = DateTime.Now;
            consultation.Id = (int)_db.Insert(
                @"INSERT INTO consultations (patient_id, doctor_id, appointment_id, consultation_date, diagnosis, treatment_notes, created_at)
                  VALUES (@patient, @doctor, @appointment, @date, @diagnosis, @notes, @now)",
                ("@patient", consultation.PatientId), ("@doctor", consultation.DoctorId),
                ("@appointment", consultation.AppointmentId), ("@date", consultation.ConsultationDate),
                ("@diagnosis", consultation.Diagnosis), ("@notes", consultation.TreatmentNotes), ("@now", now));
            consultation.CreatedAt = now;
            return consultation;
        }

        public bool Update(int id, DateTime date, string diagnosis, string treatmentNotes) =>
            _db.Execute(
                @"UPDATE consultations SET consultation_date = @date, diagnosis = @diagnosis, treatment_notes = @notes
                  WHERE consultation_id = @id",
                ("@id", id), ("@date", date), ("@diagnosis", diagnosis), ("@notes", treatmentNotes)) > 0;

        public bool AnyForPatient(int patientId) =>
            _db.Exists("SELECT 1 FROM consultations WHERE patient_id = @id LIMIT 1", ("@id", patientId));

        public bool AnyForDoctor(int doctorId) =>
            _db.Exists("SELECT 1 FROM consultations WHERE doctor_id = @id LIMIT 1", ("@id", doctorId));

        private static Consultation Map(DbDataReader r) => new()
        {
            Id = r.Get<int>("consultation_id"),
            PatientId = r.Get<int>("patient_id"),
            DoctorId = r.Get<int>("doctor_id"),
            AppointmentId = r.GetIntOrNull("appointment_id"),
            ConsultationDate = r.GetDateTime(r.GetOrdinal("consultation_date")),
            Diagnosis = r.GetString(r.GetOrdinal("diagnosis")),
            TreatmentNotes = r.GetString(r.GetOrdinal("treatment_notes")),
            CreatedAt = r.GetDateTime(r.GetOrdinal("created_at"))
        };
    }
}
