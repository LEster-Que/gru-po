using System.ComponentModel.DataAnnotations;

namespace gru_po.Models.Requests
{
    public class PatientRequest
    {
        public int Id { get; set; }   // set from the page address when editing

        [Required(ErrorMessage = "Full name is required.")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Date of birth is required.")]
        public DateTime? DateOfBirth { get; set; }

        [Required(ErrorMessage = "Gender is required.")]
        [AllowedValues("Female", "Male", "Other", ErrorMessage = "Gender must be Female, Male or Other.")]
        public string Gender { get; set; } = "";

        [Required(ErrorMessage = "Phone number is required.")]
        public string Phone { get; set; } = "";

        public string? Address { get; set; }

        public string? Notes { get; set; }
    }
}
