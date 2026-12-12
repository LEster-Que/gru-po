using gru_po.Models;
using MySqlConnector;

namespace gru_po.Services
{
    public class PatientStore
    {
        private readonly ClinicDb? _db;
        private readonly List<Patient> _patients = new();
        private readonly object _lock = new();
        private int _nextId = 1;

        public PatientStore(ClinicDb? db = null)
        {
            _db = db;
        }

        public List<Patient> GetAll()
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"SELECT patient_id, full_name, date_of_birth, gender, phone, address, notes
                      FROM patients ORDER BY full_name;", conn);
                using var reader = cmd.ExecuteReader();
                var list = new List<Patient>();
                while (reader.Read()) list.Add(ReadPatient(reader));
                return list;
            }

            lock (_lock) return _patients.OrderBy(p => p.FullName).ToList();
        }

        public Patient? Get(int id)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"SELECT patient_id, full_name, date_of_birth, gender, phone, address, notes
                      FROM patients WHERE patient_id = @id LIMIT 1;", conn);
                cmd.Parameters.AddWithValue("@id", id);
                using var reader = cmd.ExecuteReader();
                return reader.Read() ? ReadPatient(reader) : null;
            }

            lock (_lock) return _patients.FirstOrDefault(p => p.Id == id);
        }

        public Patient Add(Patient patient)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"INSERT INTO patients (full_name, date_of_birth, gender, phone, address, notes)
                      VALUES (@name, @dob, @gender, @phone, @address, @notes);
                      SELECT LAST_INSERT_ID();", conn);
                cmd.Parameters.AddWithValue("@name", patient.FullName);
                cmd.Parameters.AddWithValue("@dob", patient.DateOfBirth.Date);
                cmd.Parameters.AddWithValue("@gender", patient.Gender);
                cmd.Parameters.AddWithValue("@phone", patient.Phone);
                cmd.Parameters.AddWithValue("@address", (object?)patient.Address ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@notes", (object?)patient.Notes ?? DBNull.Value);
                patient.Id = Convert.ToInt32(cmd.ExecuteScalar());
                return patient;
            }

            lock (_lock)
            {
                patient.Id = _nextId++;
                _patients.Add(patient);
                return patient;
            }
        }

        public bool Update(Patient updated)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"UPDATE patients
                      SET full_name = @name, date_of_birth = @dob, gender = @gender,
                          phone = @phone, address = @address, notes = @notes
                      WHERE patient_id = @id;", conn);
                cmd.Parameters.AddWithValue("@id", updated.Id);
                cmd.Parameters.AddWithValue("@name", updated.FullName);
                cmd.Parameters.AddWithValue("@dob", updated.DateOfBirth.Date);
                cmd.Parameters.AddWithValue("@gender", updated.Gender);
                cmd.Parameters.AddWithValue("@phone", updated.Phone);
                cmd.Parameters.AddWithValue("@address", (object?)updated.Address ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@notes", (object?)updated.Notes ?? DBNull.Value);
                return cmd.ExecuteNonQuery() > 0;
            }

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
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand("DELETE FROM patients WHERE patient_id = @id;", conn);
                cmd.Parameters.AddWithValue("@id", id);
                return cmd.ExecuteNonQuery() > 0;
            }

            lock (_lock) return _patients.RemoveAll(p => p.Id == id) > 0;
        }

        private static Patient ReadPatient(MySqlDataReader reader) => new()
        {
            Id = reader.GetInt32("patient_id"),
            FullName = reader.GetString("full_name"),
            DateOfBirth = reader.GetDateTime("date_of_birth"),
            Gender = reader.GetString("gender"),
            Phone = reader.GetString("phone"),
            Address = reader.IsDBNull(reader.GetOrdinal("address")) ? null : reader.GetString("address"),
            Notes = reader.IsDBNull(reader.GetOrdinal("notes")) ? null : reader.GetString("notes")
        };
    }
}
