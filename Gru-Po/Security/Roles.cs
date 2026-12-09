using gru_po.Models;

namespace gru_po.Security
{
    // Role names for [Authorize(Roles = ...)], built from the enum so they can't be mistyped
    public static class Roles
    {
        public const string Admin = nameof(UserRole.Admin);
        public const string Doctor = nameof(UserRole.Doctor);
        public const string Patient = nameof(UserRole.Patient);

        public const string AdminOrDoctor = Admin + "," + Doctor;
    }
}
