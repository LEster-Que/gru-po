using gru_po.Models;
using gru_po.Models.Requests;

namespace gru_po.Services
{
    // Sign up and log in checks. (Doctor logins are created when an admin adds the doctor.)
    public class AccountService
    {
        private readonly UserStore _users;
        private readonly PatientStore _patients;
        private readonly LoginThrottle _throttle;

        // ASP.NET passes in the three objects below automatically (this is the "injection")
        public AccountService(UserStore users, PatientStore patients, LoginThrottle throttle)
        {
            _users = users;
            _patients = patients;
            _throttle = throttle;
        }

        // A patient signs up: creates the patient record AND the login
        public Result<User> Register(RegisterRequest request)
        {
            var dateOfBirth = request.DateOfBirth!.Value;
            if (dateOfBirth.Date > DateTime.Today)
                return Result<User>.Invalid("Date of birth cannot be in the future.");

            var patient = _patients.Add(new Patient
            {
                FullName = request.Name.Trim(),
                DateOfBirth = dateOfBirth,
                Gender = request.Gender,
                Phone = request.Phone.Trim(),
                Address = request.Address?.Trim()
            });

            var user = _users.Create(request.Name.Trim(), request.Email.Trim(), request.Password, UserRole.Patient, patientId: patient.Id);
            if (user == null)
            {
                _patients.Delete(patient.Id);   // undo, the email was taken
                return Result<User>.Conflict("That email is already registered.");
            }

            return Result<User>.Success(user);
        }

        public Result<User> Login(LoginRequest request)
        {
            var key = request.Email.Trim().ToLowerInvariant();

            // Too many wrong passwords recently? Refuse before even checking the password
            if (_throttle.IsLocked(key, out var wait))
                return Result<User>.Unauthorized($"Too many failed attempts. Try again in {Math.Ceiling(wait.TotalMinutes)} minute(s).");

            var user = _users.Validate(request.Email, request.Password);
            if (user == null)
            {
                _throttle.RecordFailure(key);   // count this wrong attempt
                return Result<User>.Unauthorized("Invalid email or password.");
            }

            _throttle.Reset(key);               // correct password: clear the failure count
            return Result<User>.Success(user);
        }
    }
}