namespace gru_po.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Email { get; set; } = "";
        public string PasswordHash { get; set; } = "";
        public UserRole Role { get; set; }

        // A Patient account is linked to its patient record, a Doctor account to its doctor profile
        public int? PatientId { get; set; }
        public int? DoctorId { get; set; }
        public int? AdminId { get; set; }
    }
}
