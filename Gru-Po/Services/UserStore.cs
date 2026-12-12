using gru_po.Models;
using Microsoft.AspNetCore.Identity;
using MySqlConnector;

namespace gru_po.Services
{
    // User accounts backed by MySQL when DefaultConnection is configured, or in-memory otherwise.
    public class UserStore
    {
        private readonly ClinicDb? _db;
        private readonly List<User> _users = new();
        private readonly object _lock = new();
        private readonly PasswordHasher<User> _hasher = new();
        private int _nextId = 1;

        public UserStore(ClinicDb? db = null)
        {
            _db = db;
        }

        // Returns null if the email is already used
        public User? Create(string name, string email, string password, UserRole role, int? patientId = null, int? doctorId = null)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using (var check = new MySqlCommand("SELECT 1 FROM users WHERE LOWER(email) = LOWER(@email) LIMIT 1;", conn))
                {
                    check.Parameters.AddWithValue("@email", email);
                    if (check.ExecuteScalar() != null) return null;
                }

                var user = new User
                {
                    Name = name,
                    Email = email,
                    Role = role,
                    PatientId = patientId,
                    DoctorId = doctorId
                };
                user.PasswordHash = _hasher.HashPassword(user, password);

                using var cmd = new MySqlCommand(
                    @"INSERT INTO users (name, email, password_hash, role, doctor_id, patient_id)
                      VALUES (@name, @email, @hash, @role, @doctorId, @patientId);
                      SELECT LAST_INSERT_ID();", conn);
                cmd.Parameters.AddWithValue("@name", user.Name);
                cmd.Parameters.AddWithValue("@email", user.Email);
                cmd.Parameters.AddWithValue("@hash", user.PasswordHash);
                cmd.Parameters.AddWithValue("@role", user.Role.ToString());
                cmd.Parameters.AddWithValue("@doctorId", (object?)user.DoctorId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@patientId", (object?)user.PatientId ?? DBNull.Value);
                user.Id = Convert.ToInt32(cmd.ExecuteScalar());
                return user;
            }

            lock (_lock)
            {
                if (_users.Any(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase)))
                    return null;

                var user = new User
                {
                    Id = _nextId++,
                    Name = name,
                    Email = email,
                    Role = role,
                    PatientId = patientId,
                    DoctorId = doctorId
                };
                user.PasswordHash = _hasher.HashPassword(user, password);
                _users.Add(user);
                return user;
            }
        }

        // Returns the user if the email and password match, otherwise null
        public User? Validate(string email, string password)
        {
            User? user;
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"SELECT user_id, name, email, password_hash, role, patient_id, doctor_id
                      FROM users WHERE LOWER(email) = LOWER(@email) LIMIT 1;", conn);
                cmd.Parameters.AddWithValue("@email", email.Trim());
                using var reader = cmd.ExecuteReader();
                user = reader.Read() ? ReadUser(reader) : null;
            }
            else
            {
                lock (_lock) user = _users.FirstOrDefault(u => u.Email.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase));
            }

            if (user == null) return null;

            var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
            return result == PasswordVerificationResult.Failed ? null : user;
        }

        public User? Get(int id)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"SELECT user_id, name, email, password_hash, role, patient_id, doctor_id
                      FROM users WHERE user_id = @id LIMIT 1;", conn);
                cmd.Parameters.AddWithValue("@id", id);
                using var reader = cmd.ExecuteReader();
                return reader.Read() ? ReadUser(reader) : null;
            }

            lock (_lock) return _users.FirstOrDefault(u => u.Id == id);
        }

        public bool AnyUsers()
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand("SELECT 1 FROM users LIMIT 1;", conn);
                return cmd.ExecuteScalar() != null;
            }

            lock (_lock) return _users.Count > 0;
        }

        // Keep the name on the login in step with the patient / doctor record
        public void RenameByPatientId(int patientId, string name)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand("UPDATE users SET name = @name WHERE patient_id = @patientId;", conn);
                cmd.Parameters.AddWithValue("@name", name);
                cmd.Parameters.AddWithValue("@patientId", patientId);
                cmd.ExecuteNonQuery();
                return;
            }

            lock (_lock) foreach (var u in _users.Where(u => u.PatientId == patientId)) u.Name = name;
        }

        public void RenameByDoctorId(int doctorId, string name)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand("UPDATE users SET name = @name WHERE doctor_id = @doctorId;", conn);
                cmd.Parameters.AddWithValue("@name", name);
                cmd.Parameters.AddWithValue("@doctorId", doctorId);
                cmd.ExecuteNonQuery();
                return;
            }

            lock (_lock) foreach (var u in _users.Where(u => u.DoctorId == doctorId)) u.Name = name;
        }

        public void DeleteByPatientId(int patientId)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand("DELETE FROM users WHERE patient_id = @patientId;", conn);
                cmd.Parameters.AddWithValue("@patientId", patientId);
                cmd.ExecuteNonQuery();
                return;
            }

            lock (_lock) _users.RemoveAll(u => u.PatientId == patientId);
        }

        public void DeleteByDoctorId(int doctorId)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand("DELETE FROM users WHERE doctor_id = @doctorId;", conn);
                cmd.Parameters.AddWithValue("@doctorId", doctorId);
                cmd.ExecuteNonQuery();
                return;
            }

            lock (_lock) _users.RemoveAll(u => u.DoctorId == doctorId);
        }

        private static User ReadUser(MySqlDataReader reader) => new()
        {
            Id = reader.GetInt32("user_id"),
            Name = reader.GetString("name"),
            Email = reader.GetString("email"),
            PasswordHash = reader.GetString("password_hash"),
            Role = Enum.Parse<UserRole>(reader.GetString("role")),
            PatientId = reader.IsDBNull(reader.GetOrdinal("patient_id")) ? null : reader.GetInt32("patient_id"),
            DoctorId = reader.IsDBNull(reader.GetOrdinal("doctor_id")) ? null : reader.GetInt32("doctor_id")
        };
    }
}
