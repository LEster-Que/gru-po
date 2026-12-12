namespace GruPo.PlaywrightTests.Utils;

public static class TestConfig
{
    public static string BaseUrl =>
        (Environment.GetEnvironmentVariable("BASE_URL") ?? "http://localhost:5082").TrimEnd('/');

    public static string AdminEmail =>
        Environment.GetEnvironmentVariable("ADMIN_EMAIL") ?? "admin@clinic.com";

    public static string AdminPassword =>
        Environment.GetEnvironmentVariable("ADMIN_PASSWORD") ?? "Admin123!";

    public static string DoctorEmail =>
        Environment.GetEnvironmentVariable("DOCTOR_EMAIL") ?? "christianny@clinic.com";

    public static string SecondDoctorEmail =>
        Environment.GetEnvironmentVariable("SECOND_DOCTOR_EMAIL") ?? "chauncy@clinic.com";

    public static string DoctorPassword =>
        Environment.GetEnvironmentVariable("DOCTOR_PASSWORD") ?? "Doctor123!";

    public static string PatientEmail =>
        Environment.GetEnvironmentVariable("PATIENT_EMAIL") ?? "james@clinic.com";

    public static string PatientPassword =>
        Environment.GetEnvironmentVariable("PATIENT_PASSWORD") ?? "Patient123!";

    public static int DefaultTimeout => 10_000;
}
