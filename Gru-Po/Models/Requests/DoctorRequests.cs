using System.ComponentModel.DataAnnotations;

namespace gru_po.Models.Requests
{
    // The doctor details an admin can edit
    public class DoctorRequest
    {
        public int Id { get; set; }   // set from the page address when editing

        [Required(ErrorMessage = "Full name is required.")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Specialization is required.")]
        public string Specialization { get; set; } = "";

        [Required(ErrorMessage = "Phone number is required.")]
        public string Phone { get; set; } = "";

        // A doctor who is not accepting appointments cannot be booked
        public bool IsActive { get; set; } = true;
    }

    // Adding a doctor also creates the doctor's login
    public class CreateDoctorRequest : DoctorRequest
    {
        [Required(ErrorMessage = "Email is required (the doctor logs in with it).")]
        [EmailAddress(ErrorMessage = "Email is not valid.")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "A starting password is required.")]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters.")]
        public string Password { get; set; } = "";
    }

    // One block of working hours, e.g. Monday 09:00-12:00
    public class AvailabilitySlotRequest
    {
        [Required(ErrorMessage = "Day is required (e.g. Monday).")]
        public DayOfWeek? Day { get; set; }

        [Required(ErrorMessage = "Start time is required (e.g. 09:00).")]
        public TimeOnly? StartTime { get; set; }

        [Required(ErrorMessage = "End time is required (e.g. 12:00).")]
        public TimeOnly? EndTime { get; set; }
    }
}
