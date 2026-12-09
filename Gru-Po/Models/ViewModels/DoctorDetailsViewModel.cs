namespace gru_po.Models.ViewModels
{
    public class DoctorDetailsViewModel
    {
        public Doctor Doctor { get; set; } = new();
        public DateTime Date { get; set; }                       // the day whose free slots are shown
        public List<DateTime> OpenSlots { get; set; } = new();
    }
}
