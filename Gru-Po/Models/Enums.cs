namespace gru_po.Models
{
    public enum UserRole
    {
        Admin,
        Doctor,
        Patient
    }

    public enum AppointmentStatus
    {
        Pending,    // requested by the patient, waiting for an answer
        Approved,   // accepted by the doctor or approved by an admin
        Completed,  // the visit happened
        Cancelled   // cancelled by the patient, declined by the doctor, or cancelled by an admin
    }
}
