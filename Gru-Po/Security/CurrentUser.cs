using System.Security.Claims;
using gru_po.Models;

namespace gru_po.Security
{
    // Who is using the site. Built from the login cookie and passed to the services,
    // which use it to decide what that person is allowed to see and do.
    public record CurrentUser(int UserId, string Name, UserRole Role, int? PatientId, int? DoctorId)
    {
        public bool IsAdmin => Role == UserRole.Admin;
        public bool IsDoctor => Role == UserRole.Doctor;
        public bool IsPatient => Role == UserRole.Patient;
    }

    public static class ClaimsPrincipalExtensions
    {
        public const string PatientIdClaim = "patientId";
        public const string DoctorIdClaim = "doctorId";

        public static CurrentUser ToCurrentUser(this ClaimsPrincipal principal)
        {
            int? ReadId(string type) =>
                int.TryParse(principal.FindFirstValue(type), out var id) ? id : null;

            return new CurrentUser(
                UserId: ReadId(ClaimTypes.NameIdentifier) ?? 0,
                Name: principal.FindFirstValue(ClaimTypes.Name) ?? "",
                Role: Enum.TryParse<UserRole>(principal.FindFirstValue(ClaimTypes.Role), out var role) ? role : UserRole.Patient,
                PatientId: ReadId(PatientIdClaim),
                DoctorId: ReadId(DoctorIdClaim));
        }

        // What goes into the login cookie for this user
        public static ClaimsPrincipal ToPrincipal(this User user, string authenticationType)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.Name),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Role, user.Role.ToString())
            };
            if (user.PatientId is int patientId)
                claims.Add(new Claim(PatientIdClaim, patientId.ToString()));
            if (user.DoctorId is int doctorId)
                claims.Add(new Claim(DoctorIdClaim, doctorId.ToString()));

            return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType));
        }
    }
}
