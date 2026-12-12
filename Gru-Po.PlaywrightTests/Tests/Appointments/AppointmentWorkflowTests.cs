using FluentAssertions;
using NUnit.Framework;
using GruPo.PlaywrightTests.Utils;

namespace GruPo.PlaywrightTests.Tests.Appointments;

[TestFixture]
[Category("Appointments")]
public class AppointmentWorkflowTests : BaseTest
{
    [Test]
    [Description("TC-APT-01: Patient requests an appointment in a valid open slot")]
    public async Task Patient_RequestsAppointment_ValidSlot_CreatesPendingRequest()
    {
        var slot = TestData.ToDateTimeLocal(TestData.FutureWorkday(3).AddHours(11));
        var reason = $"Annual checkup {Guid.NewGuid():N}"[..24];

        await LoginAsPatient();
        await AppointmentsPage.NavigateCreate();
        await AppointmentsPage.FillAppointmentForm("Dr. Christianny (General Practice)", slot, reason);
        await AppointmentsPage.SubmitForm();

        var notice = await AppointmentsPage.GetFlashSuccess();
        notice.Should().Contain("Appointment requested. It is Pending");

        (await AppointmentsPage.GetStatusBadgeText()).Trim().Should().Be("Pending");
        var body = await AppointmentsPage.GetMainContentText();
        body.Should().Contain("Dr. Christianny");
        body.Should().Contain(reason);
    }

    [Test]
    [Description("TC-APT-02: Patient cannot book outside doctor schedule, off 30-minute interval, or in the past")]
    public async Task Patient_RequestsAppointment_InvalidTimes_AreRejected()
    {
        await LoginAsPatient();

        // 1. Weekend (outside Dr. Christianny's Mon-Fri schedule)
        var weekendSlot = TestData.ToDateTimeLocal(TestData.NextWeekend().AddHours(10));
        await AppointmentsPage.NavigateCreate();
        await AppointmentsPage.FillAppointmentForm("Dr. Christianny (General Practice)", weekendSlot, "Weekend test");
        await AppointmentsPage.SubmitForm();
        (await AppointmentsPage.GetValidationSummary()).Should().Contain("is not available");

        // 2. Off 30-minute interval (e.g., 10:15 AM)
        var offIntervalSlot = TestData.ToDateTimeLocal(TestData.FutureWorkday(4).AddHours(10).AddMinutes(15));
        await AppointmentsPage.FillAppointmentForm("Dr. Christianny (General Practice)", offIntervalSlot, "Off interval test");
        await AppointmentsPage.SubmitForm();
        (await AppointmentsPage.GetValidationSummary()).Should().Contain("Appointments start every 30 minutes");

        // 3. Past date
        var pastSlot = TestData.ToDateTimeLocal(DateTime.Today.AddDays(-2).AddHours(10));
        await AppointmentsPage.FillAppointmentForm("Dr. Christianny (General Practice)", pastSlot, "Past date test");
        await AppointmentsPage.SubmitForm();
        (await AppointmentsPage.GetValidationSummary()).Should().Contain("must be in the future");
    }

    [Test]
    [Description("TC-APT-03: Double-booking an already taken doctor time slot is rejected")]
    public async Task Patient_DoubleBooksDoctorSlot_ShowsConflictError()
    {
        var slot = TestData.ToDateTimeLocal(TestData.FutureWorkday(5).AddHours(14));

        await LoginAsPatient();
        await AppointmentsPage.NavigateCreate();
        await AppointmentsPage.FillAppointmentForm("Dr. Christianny (General Practice)", slot, "First booking");
        await AppointmentsPage.SubmitForm();
        (await AppointmentsPage.GetFlashSuccess()).Should().Contain("Appointment requested");

        await AppointmentsPage.NavigateCreate();
        await AppointmentsPage.FillAppointmentForm("Dr. Christianny (General Practice)", slot, "Conflicting booking");
        await AppointmentsPage.SubmitForm();

        var error = await AppointmentsPage.GetValidationSummary();
        error.Should().Contain("already has an appointment within 30 minutes");
    }

    [Test]
    [Description("TC-APT-04: Patient edits their own Pending appointment request")]
    public async Task Patient_EditsPendingAppointment_UpdatesDetails()
    {
        var initialSlot = TestData.ToDateTimeLocal(TestData.FutureWorkday(6).AddHours(9));
        var updatedSlot = TestData.ToDateTimeLocal(TestData.FutureWorkday(6).AddHours(10));
        var initialReason = $"Initial reason {Guid.NewGuid():N}"[..24];
        var updatedReason = $"Updated reason {Guid.NewGuid():N}"[..24];

        await LoginAsPatient();
        await AppointmentsPage.NavigateCreate();
        await AppointmentsPage.FillAppointmentForm("Dr. Christianny (General Practice)", initialSlot, initialReason);
        await AppointmentsPage.SubmitForm();

        await AppointmentsPage.ClickActionLink("Edit this request");
        await AppointmentsPage.FillAppointmentForm("Dr. Christianny (General Practice)", updatedSlot, updatedReason);
        await AppointmentsPage.SubmitForm();

        var notice = await AppointmentsPage.GetFlashSuccess();
        notice.Should().Contain("Your request was updated.");
        (await AppointmentsPage.GetMainContentText()).Should().Contain(updatedReason);
    }

    [Test]
    [Description("TC-APT-05: Doctor accepts a Pending request and marks the Approved visit Completed")]
    public async Task Doctor_AcceptsAndCompletesAppointment_UpdatesStatusLifecycle()
    {
        var slot = TestData.ToDateTimeLocal(TestData.FutureWorkday(7).AddHours(15));
        var reason = $"Lifecycle test {Guid.NewGuid():N}"[..24];

        await LoginAsPatient();
        await AppointmentsPage.NavigateCreate();
        await AppointmentsPage.FillAppointmentForm("Dr. Christianny (General Practice)", slot, reason);
        await AppointmentsPage.SubmitForm();
        await AppointmentsPage.Logout();

        await LoginAsDoctor(TestConfig.DoctorEmail);
        await AppointmentsPage.NavigateIndex();
        await AppointmentsPage.OpenByReason(reason);

        await AppointmentsPage.ClickActionButton("Accept");
        (await AppointmentsPage.GetFlashSuccess()).Should().Contain("Appointment accepted.");
        (await AppointmentsPage.GetStatusBadgeText()).Trim().Should().Be("Approved");

        await AppointmentsPage.ClickActionButton("Mark as completed");
        (await AppointmentsPage.GetFlashSuccess()).Should().Contain("Appointment marked as completed.");
        (await AppointmentsPage.GetStatusBadgeText()).Trim().Should().Be("Completed");
    }

    [Test]
    [Description("TC-APT-06: Admin reschedules an Approved appointment to a different doctor, reverting status to Pending")]
    public async Task Admin_ReschedulesApprovedAppointmentToNewDoctor_RevertsToPending()
    {
        var initialSlot = TestData.ToDateTimeLocal(TestData.FutureWorkday(8).AddHours(11));
        var newSlot = TestData.ToDateTimeLocal(TestData.FutureWorkday(8).AddHours(13));
        var reason = $"Reschedule test {Guid.NewGuid():N}"[..24];

        await LoginAsPatient();
        await AppointmentsPage.NavigateCreate();
        await AppointmentsPage.FillAppointmentForm("Dr. Christianny (General Practice)", initialSlot, reason);
        await AppointmentsPage.SubmitForm();
        await AppointmentsPage.Logout();

        await LoginAsAdmin();
        await AppointmentsPage.NavigateIndex();
        await AppointmentsPage.OpenByReason(reason);
        await AppointmentsPage.ClickActionButton("Approve");
        (await AppointmentsPage.GetStatusBadgeText()).Trim().Should().Be("Approved");

        await AppointmentsPage.ClickActionLink("Reschedule");
        await AppointmentsPage.Reschedule("Dr. Chauncy (Cardiology)", newSlot);

        (await AppointmentsPage.GetFlashSuccess()).Should().Contain("Appointment was rescheduled.");
        (await AppointmentsPage.GetStatusBadgeText()).Trim().Should().Be("Pending");
        (await AppointmentsPage.GetMainContentText()).Should().Contain("Dr. Chauncy");
    }

    [Test]
    [Description("TC-APT-07: Appointment status summary counts match filtered list views")]
    public async Task AppointmentSummaryCounts_MatchFilteredLists()
    {
        await LoginAsAdmin();
        await AppointmentsPage.NavigateIndex();

        var total = await AppointmentsPage.GetSummaryCount("All");
        var pending = await AppointmentsPage.GetSummaryCount("Pending");
        var approved = await AppointmentsPage.GetSummaryCount("Approved");
        var completed = await AppointmentsPage.GetSummaryCount("Completed");
        var cancelled = await AppointmentsPage.GetSummaryCount("Cancelled");

        total.Should().Be(pending + approved + completed + cancelled);

        await AppointmentsPage.NavigateIndex("Pending");
        var badges = await AppointmentsPage.GetVisibleStatusBadges();
        badges.Count.Should().Be(pending);
        badges.Should().AllSatisfy(b => b.Trim().Should().Be("Pending"));
    }
}
