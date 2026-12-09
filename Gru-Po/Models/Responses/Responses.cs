namespace gru_po.Models.Responses
{

    public record AppointmentResponse(
        int Id,
        int PatientId,
        string PatientName,
        int DoctorId,
        string DoctorName,
        string? Specialization,
        DateTime AppointmentDate,
        string Reason,
        AppointmentStatus Status,
        DateTime CreatedAt,
        DateTime UpdatedAt);

    public record AppointmentSummaryResponse(int Pending, int Approved, int Completed, int Cancelled, int Total);

    public record ConsultationResponse(
        int Id,
        int PatientId,
        string PatientName,
        int DoctorId,
        string DoctorName,
        int? AppointmentId,
        DateTime ConsultationDate,
        string Diagnosis,
        string TreatmentNotes,
        DateTime CreatedAt);

    public record OpenSlotsResponse(int DoctorId, string DoctorName, DateTime Date, List<DateTime> AvailableSlots);
}
