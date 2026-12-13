using FluentAssertions;
using NUnit.Framework;
using GruPo.PlaywrightTests.Utils;

namespace GruPo.PlaywrightTests.Tests.AppointmentTracking;

[TestFixture]
[Category("F-05 Appointment Tracking")]
public class AppointmentTrackingTests : BaseTest
{
    [Test]
    [Description("TC-21 (APT-9): Compare each status count with the appointments listed")]
    public async Task TC21_StatusCounts_EqualListedAppointmentsPerStatus()
    {
        await LoginAsAdmin();
        await AppointmentsPage.NavigateIndex();

        var total = await AppointmentsPage.GetSummaryCount("All");
        var pending = await AppointmentsPage.GetSummaryCount("Pending");
        var approved = await AppointmentsPage.GetSummaryCount("Approved");
        var completed = await AppointmentsPage.GetSummaryCount("Completed");
        var cancelled = await AppointmentsPage.GetSummaryCount("Cancelled");

        total.Should().Be(pending + approved + completed + cancelled);

        await AppointmentsPage.NavigateIndex("Approved");
        (await AppointmentsPage.GetVisibleStatusBadges()).Count.Should().Be(approved);
    }

    [Test]
    [Description("TC-22 (APT-9): Filter the appointment list by Pending")]
    public async Task TC22_FilterAppointmentListByPending_DisplaysOnlyPending()
    {
        await LoginAsAdmin();
        await AppointmentsPage.NavigateIndex("Pending");

        var badges = await AppointmentsPage.GetVisibleStatusBadges();
        badges.Should().NotBeEmpty();
        badges.Should().AllSatisfy(b => b.Trim().Should().Be("Pending"));
    }

    [Test]
    [Description("TC-23 (APT-8): View the appointment list as a patient")]
    public async Task TC23_ViewAppointmentListAsPatient_ShowsOnlyOwnAppointments()
    {
        await LoginAsPatient();
        await AppointmentsPage.NavigateIndex();

        var reasons = await AppointmentsPage.GetVisibleSlipReasons();
        reasons.Should().Contain("Follow-up check-up");
        reasons.Should().NotContain("Blood pressure monitoring");
        reasons.Should().NotContain("Fever and sore throat");
    }

    [Test]
    [Description("TC-24 (APT-3, BR-4): Cancel a Pending appointment as its patient")]
    public async Task TC24_Patient_CancelsPendingAppointment_StatusBecomesCancelledWithNoActions()
    {
        var slot = TestData.ToDateTimeLocal(TestData.FutureWorkday(7).AddHours(10).AddMinutes(30));
        var reason = $"Cancel test {Guid.NewGuid():N}"[..22];

        await LoginAsPatient();
        await AppointmentsPage.NavigateCreate();
        await AppointmentsPage.FillAppointmentForm("Dr. Christianny (General Practice)", slot, reason);
        await AppointmentsPage.SubmitForm();

        await AppointmentsPage.ClickActionButton("Cancel appointment");
        (await AppointmentsPage.GetFlashSuccess()).Should().Contain("Appointment cancelled.");
        (await AppointmentsPage.GetStatusBadgeText()).Trim().Should().Be("Cancelled");
        (await AppointmentsPage.GetActionsPanelText()).Should().Contain("No actions are available for a Cancelled appointment.");
    }

    [Test]
    [Description("TC-25 (APT-14): Request the time of a cancelled appointment again")]
    public async Task TC25_RequestTimeOfCancelledAppointmentAgain_SavedAsPending()
    {
        var slot = TestData.ToDateTimeLocal(TestData.FutureWorkday(8).AddHours(13).AddMinutes(30));

        await LoginAsPatient();
        await AppointmentsPage.NavigateCreate();
        await AppointmentsPage.FillAppointmentForm("Dr. Christianny (General Practice)", slot, "Initial request to cancel");
        await AppointmentsPage.SubmitForm();

        await AppointmentsPage.ClickActionButton("Cancel appointment");
        (await AppointmentsPage.GetStatusBadgeText()).Trim().Should().Be("Cancelled");

        await AppointmentsPage.NavigateCreate();
        await AppointmentsPage.FillAppointmentForm("Dr. Christianny (General Practice)", slot, "Rebooked after cancel");
        await AppointmentsPage.SubmitForm();

        (await AppointmentsPage.GetFlashSuccess()).Should().Contain("Appointment requested. It is Pending");
        (await AppointmentsPage.GetStatusBadgeText()).Trim().Should().Be("Pending");
    }
}
