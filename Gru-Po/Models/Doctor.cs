namespace gru_po.Models
{
    public class Doctor
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string Specialization { get; set; } = "";
        public string Phone { get; set; } = "";
        public string? Email { get; set; }

        // A doctor who is not active cannot receive new appointments
        public bool IsActive { get; set; } = true;

        // Weekly schedule, e.g. Monday 09:00-12:00
        public List<AvailabilitySlot> Availability { get; set; } = new();
    }

    public class AvailabilitySlot
    {
        public DayOfWeek Day { get; set; }
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }
    }
}
