using gru_po.Models.Responses;

namespace gru_po.Models.ViewModels
{
    public class PatientDetailsViewModel
    {
        public Patient Patient { get; set; } = new();
        public List<AppointmentResponse> Appointments { get; set; } = new();

        // Only filled in for people allowed to read diagnoses (doctors and admins)
        public List<ConsultationResponse>? Consultations { get; set; }
    }
}
