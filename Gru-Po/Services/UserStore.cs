using System.Data.Common;
using gru_po.Models;
using Microsoft.AspNetCore.Identity;
using MySqlConnector;

namespace gru_po.Services
{
    // Login accounts, saved in the MySQL "users" table. Passwords are stored hashed.
    public class UserStore
    {
        private const string Columns = "user_id, name, email, password_hash, role, admin_id, doctor_id, patient_id";
        private readonly Db _db;
        private readonly PasswordHasher<User> _hasher = new();

        public UserStore(Db db) => _db = db;

        // Returns null if the email is already used
        public User? Create(string name, string email, string password, UserRole role,
                            int? patientId = null, int? doctorId = null, int? adminId = null)
        {
            var user = new User
            {
                Name = name,
                Email = email,
                Role = role,
                PatientId = patientId,
                DoctorId = doctorId,
                AdminId = adminId
            };
            user.PasswordHash = _hasher.HashPassword(user, password);

            try
            {
                return _db.InTransaction(session =>
                {
                    // An Admin login always has a row in the "admins" table
                    if (role == UserRole.Admin && user.AdminId == null)
                    {
                        user.AdminId = (int)session.Insert(
                            "INSERT INTO admins (full_name, email) VALUES (@name, @email)",
                            ("@name", name), ("@email", email));
                    }

                    user.Id = (int)session.Insert(
                        @"INSERT INTO users (name, email, password_hash, role, admin_id, doctor_id, patient_id)
                          VALUES (@name, @email, @hash, @role, @admin, @doctor, @patient)",
                        ("@name", user.Name), ("@email", user.Email), ("@hash", user.PasswordHash),
                        ("@role", user.Role.ToString()), ("@admin", user.AdminId),
                        ("@doctor", user.DoctorId), ("@patient", user.PatientId));
                    return user;
                });
            }
            catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
            {
                return null;   // the email is taken (users.email is UNIQUE)
            }
        }

        // Returns the user if the email and password match, otherwise null
        public User? Validate(string email, string password)
        {
            var user = _db.Query($"SELECT {Columns} FROM users WHERE email = @email", Map, ("@email", email.Trim()))
                          .FirstOrDefault();
            if (user == null) return null;

            var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
            return result == PasswordVerificationResult.Failed ? null : user;
        }

        public User? Get(int id) =>
            _db.Query($"SELECT {Columns} FROM users WHERE user_id = @id", Map, ("@id", id)).FirstOrDefault();

        // Keep the name on the login in step with the patient / doctor record
        public void RenameByPatientId(int patientId, string name) =>
            _db.Execute("UPDATE users SET name = @name WHERE patient_id = @id", ("@name", name), ("@id", patientId));

        public void RenameByDoctorId(int doctorId, string name) =>
            _db.Execute("UPDATE users SET name = @name WHERE doctor_id = @id", ("@name", name), ("@id", doctorId));

        public void DeleteByPatientId(int patientId) =>
            _db.Execute("DELETE FROM users WHERE patient_id = @id", ("@id", patientId));

        public void DeleteByDoctorId(int doctorId) =>
            _db.Execute("DELETE FROM users WHERE doctor_id = @id", ("@id", doctorId));

        private static User Map(DbDataReader r) => new()
        {
            Id = r.Get<int>("user_id"),
            Name = r.GetString(r.GetOrdinal("name")),
            Email = r.GetString(r.GetOrdinal("email")),
            PasswordHash = r.GetString(r.GetOrdinal("password_hash")),
            Role = r.GetEnum<UserRole>("role"),
            AdminId = r.GetIntOrNull("admin_id"),
            DoctorId = r.GetIntOrNull("doctor_id"),
            PatientId = r.GetIntOrNull("patient_id")
        };
    }
}
