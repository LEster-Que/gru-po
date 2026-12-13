using FluentAssertions;
using NUnit.Framework;
using GruPo.PlaywrightTests.Utils;

namespace GruPo.PlaywrightTests.Tests.Appointments;

[TestFixture]
[Category("F-03 Appointment Management")]
public class AppointmentWorkflowTests : BaseTest
{
    [Test]
    [Description("TC-11 (APT-1, APT-10): Request an appointment at 11:30 AM, the last slot before the lunch break")]
    public async Task TC11_RequestAppointment_At1130AmBeforeLunch_SavedAsPending()
    {
        var slot = TestData.ToDateTimeLocal(TestData.FutureWorkday(3).AddHours(11).AddMinutes(30));
        var reason = $"General check-up {Guid.NewGuid():N}"[..24];

        await LoginAsPatient();
        await AppointmentsPage.NavigateCreate();
        await AppointmentsPage.FillAppointmentForm("Dr. Christianny (General Practice)", slot, reason);
        await AppointmentsPage.SubmitForm();

        var notice = await AppointmentsPage.GetFlashSuccess();
        notice.Should().Contain("Appointment requested. It is Pending");
        (await AppointmentsPage.GetStatusBadgeText()).Trim().Should().Be("Pending");
    }

    [Test]
    [Description("TC-12 (APT-10): Request an appointment at 12:00 PM, during the doctor's lunch break")]
    public async Task TC12_RequestAppointment_At1200PmLunchBreak_IsRejected()
    {
        var lunchSlot = TestData.ToDateTimeLocal(TestData.FutureWorkday(3).AddHours(12));

        await LoginAsPatient();
        await AppointmentsPage.NavigateCreate();
        await AppointmentsPage.FillAppointmentForm("Dr. Christianny (General Practice)", lunchSlot, "Lunch break test");
        await AppointmentsPage.SubmitForm();

        var error = await AppointmentsPage.GetValidationSummary();
        error.Should().Contain("is not available");
    }

    [Test]
    [Description("TC-13 (APT-11): Request a time already taken by a Pending appointment")]
    public async Task TC13_RequestAppointment_AlreadyTakenSlot_RejectedAsConflict()
    {
        var slot = TestData.ToDateTimeLocal(TestData.FutureWorkday(4).AddHours(14));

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
    [Description("TC-14 (APT-4): Accept a Pending appointment as the assigned doctor")]
    public async Task TC14_Doctor_AcceptsPendingAppointment_StatusBecomesApproved()
    {
        var slot = TestData.ToDateTimeLocal(TestData.FutureWorkday(5).AddHours(15));
        var reason = $"Doctor accept {Guid.NewGuid():N}"[..24];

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
    }

    [Test]
    [Description("TC-15 (APT-7): Move an Approved appointment to another doctor as an administrator")]
    public async Task TC15_Admin_MovesApprovedAppointmentToAnotherDoctor_RevertsToPending()
    {
        var initialSlot = TestData.ToDateTimeLocal(TestData.FutureWorkday(6).AddHours(10));
        var newSlot = TestData.ToDateTimeLocal(TestData.FutureWorkday(6).AddHours(13));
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
}
