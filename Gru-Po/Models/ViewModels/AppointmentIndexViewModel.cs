using gru_po.Models.Responses;

namespace gru_po.Models.ViewModels
{
    public class AppointmentIndexViewModel
    {
        public List<AppointmentResponse> Appointments { get; set; } = new();
        public AppointmentSummaryResponse Summary { get; set; } = new(0, 0, 0, 0, 0);
        public AppointmentStatus? Status { get; set; }           // the filter currently chosen
    }
}
