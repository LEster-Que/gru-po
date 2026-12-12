using gru_po.Models;
using MySqlConnector;

namespace gru_po.Services
{
    public class ConsultationStore
    {
        private readonly ClinicDb? _db;
        private readonly List<Consultation> _consultations = new();
        private readonly object _lock = new();
        private int _nextId = 1;

        public ConsultationStore(ClinicDb? db = null)
        {
            _db = db;
        }

        public List<Consultation> GetAll()
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"SELECT consultation_id, patient_id, doctor_id, appointment_id, consultation_date, diagnosis, treatment_notes, created_at
                      FROM consultations ORDER BY consultation_date DESC;", conn);
                using var reader = cmd.ExecuteReader();
                var list = new List<Consultation>();
                while (reader.Read()) list.Add(ReadConsultation(reader));
                return list;
            }

            lock (_lock) return _consultations.OrderByDescending(c => c.ConsultationDate).ToList();
        }

        public Consultation? Get(int id)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"SELECT consultation_id, patient_id, doctor_id, appointment_id, consultation_date, diagnosis, treatment_notes, created_at
                      FROM consultations WHERE consultation_id = @id LIMIT 1;", conn);
                cmd.Parameters.AddWithValue("@id", id);
                using var reader = cmd.ExecuteReader();
                return reader.Read() ? ReadConsultation(reader) : null;
            }

            lock (_lock) return _consultations.FirstOrDefault(c => c.Id == id);
        }

        public Consultation? GetByAppointment(int appointmentId)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"SELECT consultation_id, patient_id, doctor_id, appointment_id, consultation_date, diagnosis, treatment_notes, created_at
                      FROM consultations WHERE appointment_id = @appointmentId LIMIT 1;", conn);
                cmd.Parameters.AddWithValue("@appointmentId", appointmentId);
                using var reader = cmd.ExecuteReader();
                return reader.Read() ? ReadConsultation(reader) : null;
            }

            lock (_lock) return _consultations.FirstOrDefault(c => c.AppointmentId == appointmentId);
        }

        public Consultation Add(Consultation consultation)
        {
            if (_db is { IsEnabled: true })
            {
                consultation.CreatedAt = DateTime.Now;
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"INSERT INTO consultations (patient_id, doctor_id, appointment_id, consultation_date, diagnosis, treatment_notes, created_at)
                      VALUES (@patientId, @doctorId, @appointmentId, @date, @diagnosis, @notes, @createdAt);
                      SELECT LAST_INSERT_ID();", conn);
                cmd.Parameters.AddWithValue("@patientId", consultation.PatientId);
                cmd.Parameters.AddWithValue("@doctorId", consultation.DoctorId);
                cmd.Parameters.AddWithValue("@appointmentId", (object?)consultation.AppointmentId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@date", consultation.ConsultationDate);
                cmd.Parameters.AddWithValue("@diagnosis", consultation.Diagnosis);
                cmd.Parameters.AddWithValue("@notes", consultation.TreatmentNotes);
                cmd.Parameters.AddWithValue("@createdAt", consultation.CreatedAt);
                consultation.Id = Convert.ToInt32(cmd.ExecuteScalar());
                return consultation;
            }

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
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"UPDATE consultations
                      SET consultation_date = @date, diagnosis = @diagnosis, treatment_notes = @notes
                      WHERE consultation_id = @id;", conn);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.Parameters.AddWithValue("@date", date);
                cmd.Parameters.AddWithValue("@diagnosis", diagnosis);
                cmd.Parameters.AddWithValue("@notes", treatmentNotes);
                return cmd.ExecuteNonQuery() > 0;
            }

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
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand("SELECT 1 FROM consultations WHERE patient_id = @patientId LIMIT 1;", conn);
                cmd.Parameters.AddWithValue("@patientId", patientId);
                return cmd.ExecuteScalar() != null;
            }

            lock (_lock) return _consultations.Any(c => c.PatientId == patientId);
        }

        public bool AnyForDoctor(int doctorId)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand("SELECT 1 FROM consultations WHERE doctor_id = @doctorId LIMIT 1;", conn);
                cmd.Parameters.AddWithValue("@doctorId", doctorId);
                return cmd.ExecuteScalar() != null;
            }

            lock (_lock) return _consultations.Any(c => c.DoctorId == doctorId);
        }

        private static Consultation ReadConsultation(MySqlDataReader reader) => new()
        {
            Id = reader.GetInt32("consultation_id"),
            PatientId = reader.GetInt32("patient_id"),
            DoctorId = reader.GetInt32("doctor_id"),
            AppointmentId = reader.IsDBNull(reader.GetOrdinal("appointment_id")) ? null : reader.GetInt32("appointment_id"),
            ConsultationDate = reader.GetDateTime("consultation_date"),
            Diagnosis = reader.GetString("diagnosis"),
            TreatmentNotes = reader.GetString("treatment_notes"),
            CreatedAt = reader.GetDateTime("created_at")
        };
    }
}
