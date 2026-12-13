using FluentAssertions;
using NUnit.Framework;
using GruPo.PlaywrightTests.Utils;

namespace GruPo.PlaywrightTests.Tests.Consultations;

[TestFixture]
[Category("F-04 Consultation Records")]
public class ConsultationTests : BaseTest
{
    [Test, Order(2)]
    [Description("TC-16 (CON-1, CON-4): Record a consultation for today's Approved appointment")]
    public async Task TC16_Doctor_RecordsConsultationForTodayApproved_CompletesAppointment()
    {
        await LoginAsDoctor(TestConfig.DoctorEmail);
        await ConsultationsPage.NavigateCreate();

        await ConsultationsPage.CreateConsultation(
            appointmentOptionContains: "Hypertension review",
            diagnosis: "Controlled stage 1 hypertension",
            treatmentNotes: "Continue current antihypertensive regimen; recheck BP in 4 weeks.");

        var notice = await ConsultationsPage.GetFlashSuccess();
        notice.Should().Contain("Consultation record saved.");

        await ConsultationsPage.ClickViewAppointmentOnDetails();
        (await AppointmentsPage.GetStatusBadgeText()).Trim().Should().Be("Completed");
    }

    [Test, Order(1)]
    [Description("TC-17 (CON-3): Record a consultation dated tomorrow")]
    public async Task TC17_Doctor_RecordsConsultationDatedTomorrow_IsRejected()
    {
        await LoginAsDoctor(TestConfig.DoctorEmail);
        await ConsultationsPage.NavigateCreate();

        var tomorrow = TestData.ToDateTimeLocal(DateTime.Now.AddDays(1));
        await ConsultationsPage.CreateConsultation(
            appointmentOptionContains: "Hypertension review",
            diagnosis: "Future date diagnosis",
            treatmentNotes: "Future date notes",
            consultationDateTimeLocal: tomorrow);

        var error = await ConsultationsPage.GetValidationSummary();
        error.Should().Contain("The consultation date cannot be in the future.");
    }

    [Test, Order(3)]
    [Description("TC-18 (CON-2): Record a consultation for an Approved appointment on a future day")]
    public async Task TC18_Doctor_RecordsConsultationForFutureAppointment_IsRejected()
    {
        await LoginAsDoctor(TestConfig.SecondDoctorEmail);
        await ConsultationsPage.NavigateCreate();

        await ConsultationsPage.CreateConsultation(
            appointmentOptionContains: "Blood pressure monitoring",
            diagnosis: "Early visit diagnosis",
            treatmentNotes: "Early visit notes");

        var error = await ConsultationsPage.GetValidationSummary();
        error.Should().Contain("This appointment hasn't happened yet.");
    }

    [Test, Order(4)]
    [Description("TC-19 (CON-2): Reopen the form after a record exists")]
    public async Task TC19_Doctor_ReopensCreateForm_RecordedAppointmentIsNotOffered()
    {
        await LoginAsDoctor(TestConfig.DoctorEmail);
        await ConsultationsPage.NavigateCreate();

        var body = await ConsultationsPage.GetMainContentText();
        if (body.Contains("No appointments are waiting for a record"))
        {
            body.Should().Contain("No appointments are waiting for a record");
            return;
        }

        var options = await ConsultationsPage.GetAppointmentOptionTexts();
        options.Should().NotContain(o => o.Contains("Hypertension review"));
        options.Should().NotContain(o => o.Contains("Cough and runny nose"));
    }

    [Test, Order(5)]
    [Description("TC-20 (CON-6): View consultation records as a patient")]
    public async Task TC20_Patient_ViewsConsultationRecords_ShowsOnlyOwnRecords()
    {
        await LoginAsPatient();
        await ConsultationsPage.NavigateIndex();

        var body = await ConsultationsPage.GetMainContentText();
        body.Should().Contain("James Desuyo");
        body.Should().Contain("Seasonal allergic rhinitis");
        body.Should().NotContain("GuingGuing Poste");
        body.Should().NotContain("Mark Reyes Julian");
    }
}
