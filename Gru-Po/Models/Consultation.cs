namespace gru_po.Models
{
    public class Consultation
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public int DoctorId { get; set; }
        public int? AppointmentId { get; set; }   // the appointment this visit belongs to, if any
        public DateTime ConsultationDate { get; set; }
        public string Diagnosis { get; set; } = "";
        public string TreatmentNotes { get; set; } = "";
        public DateTime CreatedAt { get; set; }
    }
}
