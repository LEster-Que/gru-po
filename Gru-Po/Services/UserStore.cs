using gru_po.Models;
using Microsoft.AspNetCore.Identity;

namespace gru_po.Services
{
    // In-memory user accounts (no database). Passwords are stored hashed.
    public class UserStore
    {
        private readonly List<User> _users = new();
        private readonly object _lock = new();
        private readonly PasswordHasher<User> _hasher = new();
        private int _nextId = 1;

        // Returns null if the email is already used
        public User? Create(string name, string email, string password, UserRole role, int? patientId = null, int? doctorId = null)
        {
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
            lock (_lock) user = _users.FirstOrDefault(u => u.Email.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase));
            if (user == null) return null;

            var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
            return result == PasswordVerificationResult.Failed ? null : user;
        }

        public User? Get(int id)
        {
            lock (_lock) return _users.FirstOrDefault(u => u.Id == id);
        }

        // Keep the name on the login in step with the patient / doctor record
        public void RenameByPatientId(int patientId, string name)
        {
            lock (_lock) foreach (var u in _users.Where(u => u.PatientId == patientId)) u.Name = name;
        }

        public void RenameByDoctorId(int doctorId, string name)
        {
            lock (_lock) foreach (var u in _users.Where(u => u.DoctorId == doctorId)) u.Name = name;
        }

        public void DeleteByPatientId(int patientId)
        {
            lock (_lock) _users.RemoveAll(u => u.PatientId == patientId);
        }

        public void DeleteByDoctorId(int doctorId)
        {
            lock (_lock) _users.RemoveAll(u => u.DoctorId == doctorId);
        }
    }
}
