using System.ComponentModel.DataAnnotations;

namespace gru_po.Models.Requests
{
    // A patient requesting a new appointment, or editing their own Pending one
    public class AppointmentRequest
    {
        public int Id { get; set; }   // set from the page address when editing

        [Required(ErrorMessage = "Please choose a doctor.")]
        public int? DoctorId { get; set; }

        [Required(ErrorMessage = "Appointment date and time are required.")]
        public DateTime? AppointmentDate { get; set; }

        [Required(ErrorMessage = "Reason for the visit is required.")]
        public string Reason { get; set; } = "";
    }

    // An admin moving an appointment to a new time and/or doctor
    public class RescheduleRequest
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "New appointment date and time are required.")]
        public DateTime? AppointmentDate { get; set; }

        public int? DoctorId { get; set; }
    }

    // Filters for the appointment list (all optional)
    public class AppointmentQuery
    {
        public AppointmentStatus? Status { get; set; }
        public int? PatientId { get; set; }
    }
}
