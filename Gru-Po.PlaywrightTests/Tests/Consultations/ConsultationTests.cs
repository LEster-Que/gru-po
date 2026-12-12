using FluentAssertions;
using NUnit.Framework;
using GruPo.PlaywrightTests.Utils;

namespace GruPo.PlaywrightTests.Tests.Consultations;

[TestFixture]
[Category("Consultations")]
public class ConsultationTests : BaseTest
{
    [Test, Order(2)]
    [Description("TC-CON-01: Doctor records consultation for today's Approved appointment and auto-completes it")]
    public async Task Doctor_RecordsConsultation_AutoCompletesLinkedAppointment()
    {
        await LoginAsDoctor(TestConfig.DoctorEmail);
        await ConsultationsPage.NavigateCreate();

        await ConsultationsPage.CreateConsultation(
            appointmentOptionContains: "Hypertension review",
            diagnosis: "Controlled stage 1 hypertension",
            treatmentNotes: "Continue current antihypertensive regimen; recheck BP in 4 weeks.");

        var notice = await ConsultationsPage.GetFlashSuccess();
        notice.Should().Contain("Consultation record saved.");

        var body = await ConsultationsPage.GetMainContentText();
        body.Should().Contain("Controlled stage 1 hypertension");
        body.Should().Contain("GuingGuing Poste");

        await ConsultationsPage.ClickViewAppointmentOnDetails();
        (await AppointmentsPage.GetStatusBadgeText()).Trim().Should().Be("Completed");
    }

    [Test, Order(3)]
    [Description("TC-CON-02: Doctor edits their own consultation record and updates persist")]
    public async Task Doctor_EditsOwnConsultation_PersistsUpdatedNotes()
    {
        await LoginAsDoctor(TestConfig.DoctorEmail);
        await ConsultationsPage.NavigateIndex();

        await Page.Locator("#main a", new() { HasTextString = "Open" }).First.ClickAsync();
        await Page.WaitForLoadStateAsync(Microsoft.Playwright.LoadState.NetworkIdle);

        await ConsultationsPage.ClickEditOnDetails();
        await ConsultationsPage.EditConsultation(
            diagnosis: "Updated allergic rhinitis",
            treatmentNotes: "Updated: Cetirizine 10mg once daily for 10 days.");

        var notice = await ConsultationsPage.GetFlashSuccess();
        notice.Should().Contain("Consultation record updated.");

        var body = await ConsultationsPage.GetMainContentText();
        body.Should().Contain("Updated allergic rhinitis");
        body.Should().Contain("Updated: Cetirizine 10mg once daily for 10 days.");
    }

    [Test, Order(1)]
    [Description("TC-CON-03: Doctor cannot record a consultation with a future consultation date")]
    public async Task Doctor_RecordsConsultationWithFutureDate_IsRejected()
    {
        await LoginAsDoctor(TestConfig.DoctorEmail);
        await ConsultationsPage.NavigateCreate();

        var futureDate = TestData.ToDateTimeLocal(DateTime.Now.AddDays(2));
        await ConsultationsPage.CreateConsultation(
            appointmentOptionContains: "Hypertension review",
            diagnosis: "Future test diagnosis",
            treatmentNotes: "Future test notes",
            consultationDateTimeLocal: futureDate);

        var error = await ConsultationsPage.GetValidationSummary();
        error.Should().Contain("The consultation date cannot be in the future.");
    }

    [Test]
    [Description("TC-CON-04: Appointments that already have a consultation record cannot be recorded again")]
    public async Task Doctor_AlreadyRecordedAppointment_IsExcludedFromCreateDropdown()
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
        options.Should().NotContain(o => o.Contains("Cough and runny nose"));
    }

    [Test]
    [Description("TC-CON-05: Patient views own consultation history and is denied access to consultation creation")]
    public async Task Patient_ViewsOwnConsultations_And_CannotCreateConsultation()
    {
        await LoginAsPatient();
        await ConsultationsPage.NavigateIndex();

        var body = await ConsultationsPage.GetMainContentText();
        body.Should().Contain("James Desuyo");
        body.Should().NotContain("GuingGuing Poste");

        await ConsultationsPage.NavigateCreate();
        ConsultationsPage.CurrentUrl.Should().Contain("/Account/AccessDenied");
    }
}
