using System.ComponentModel.DataAnnotations;

namespace gru_po.Models.Requests
{
    // A doctor recording the consultation for one of their appointments
    public class ConsultationRequest
    {
        [Required(ErrorMessage = "Please choose the appointment this consultation is for.")]
        public int? AppointmentId { get; set; }

        // Defaults to now when left out
        public DateTime? ConsultationDate { get; set; }

        [Required(ErrorMessage = "Diagnosis is required.")]
        public string Diagnosis { get; set; } = "";

        [Required(ErrorMessage = "Treatment notes are required.")]
        public string TreatmentNotes { get; set; } = "";
    }

    public class ConsultationUpdateRequest
    {
        public int Id { get; set; }

        public DateTime? ConsultationDate { get; set; }

        [Required(ErrorMessage = "Diagnosis is required.")]
        public string Diagnosis { get; set; } = "";

        [Required(ErrorMessage = "Treatment notes are required.")]
        public string TreatmentNotes { get; set; } = "";
    }
}
