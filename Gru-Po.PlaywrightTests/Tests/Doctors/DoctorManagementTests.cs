using FluentAssertions;
using NUnit.Framework;
using GruPo.PlaywrightTests.Utils;

namespace GruPo.PlaywrightTests.Tests.Doctors;

[TestFixture]
[Category("Doctors")]
public class DoctorManagementTests : BaseTest
{
    [Test]
    [Description("TC-DOC-01: Searching doctors by specialization filters the directory accurately")]
    public async Task SearchDoctors_BySpecialization_FiltersResults()
    {
        await LoginAsAdmin();
        await DoctorsPage.NavigateIndex();

        await DoctorsPage.SearchBySpecialization("Cardiology");
        var names = await DoctorsPage.GetVisibleDoctorNames();

        names.Should().Contain("Dr. Chauncy");
        names.Should().NotContain("Dr. Christianny");
    }

    [Test]
    [Description("TC-DOC-02: Admin creates a doctor profile and login credentials work immediately")]
    public async Task Admin_CreatesDoctor_CreatesWorkingLogin()
    {
        var email = TestData.UniqueEmail("dr");
        var doctorName = $"Dr. Rivera {Guid.NewGuid():N}"[..18];

        await LoginAsAdmin();
        await DoctorsPage.NavigateCreate();
        await DoctorsPage.CreateDoctor(
            fullName: doctorName,
            specialization: "Pediatrics",
            phone: "0917-888-1122",
            email: email,
            password: "Doctor123!");

        var notice = await DoctorsPage.GetFlashSuccess();
        notice.Should().Contain($"{doctorName} was added and can log in with {email}");
        DoctorsPage.CurrentUrl.Should().Contain("/Doctors/Schedule/");

        await DoctorsPage.Logout();
        await LoginPage.Navigate();
        await LoginPage.Login(email, "Doctor123!");

        (await LoginPage.GetSidebarUserRole()).Trim().Should().Be("Doctor");
        (await LoginPage.GetSidebarUserName()).Trim().Should().Be(doctorName);
    }

    [Test]
    [Description("TC-DOC-03: Creating a doctor with a duplicate email is rejected")]
    public async Task Admin_CreateDoctorWithDuplicateEmail_ShowsConflictError()
    {
        await LoginAsAdmin();
        await DoctorsPage.NavigateCreate();
        await DoctorsPage.CreateDoctor(
            fullName: "Dr. Duplicate",
            specialization: "Dermatology",
            phone: "0917-888-9999",
            email: TestConfig.DoctorEmail,
            password: "Doctor123!");

        var error = await DoctorsPage.GetValidationSummary();
        error.Should().Contain("That email is already registered.");
    }

    [Test]
    [Description("TC-DOC-04: Admin adds a valid weekly schedule slot and rejects overlapping or invalid slots")]
    public async Task Admin_ManagesDoctorSchedule_AllowsValidAndRejectsOverlap()
    {
        var email = TestData.UniqueEmail("sched");
        var doctorName = $"Dr. Sched {Guid.NewGuid():N}"[..16];

        await LoginAsAdmin();
        await DoctorsPage.NavigateCreate();
        await DoctorsPage.CreateDoctor(doctorName, "Neurology", "0917-444-5566", email, "Doctor123!");

        await DoctorsPage.AddScheduleSlot("Monday", "09:00", "12:00");
        var added = await DoctorsPage.GetFlashSuccess();
        added.Should().Contain("Time added to the schedule.");

        await DoctorsPage.AddScheduleSlot("Monday", "11:00", "14:00");
        var overlapError = await DoctorsPage.GetFlashError();
        overlapError.Should().Contain("overlap");

        await DoctorsPage.AddScheduleSlot("Tuesday", "14:00", "10:00");
        var invalidTimeError = await DoctorsPage.GetFlashError();
        invalidTimeError.Should().Contain("end time must be after the start time");
    }

    [Test]
    [Description("TC-DOC-05: Admin cannot delete a doctor who has appointments or consultation records")]
    public async Task Admin_DeleteDoctorWithAppointments_IsBlocked()
    {
        await LoginAsAdmin();
        await DoctorsPage.NavigateIndex();
        await DoctorsPage.OpenDoctorAction("Dr. Christianny", "Delete");
        await DoctorsPage.ConfirmDelete();

        var warning = await DoctorsPage.GetFlashError();
        warning.Should().Contain("This doctor has appointments or consultation records.");
    }

    [Test]
    [Description("TC-DOC-06: Admin deletes a doctor who has no appointments or consultation records")]
    public async Task Admin_DeletesDoctorWithoutHistory_RemovesDoctor()
    {
        var email = TestData.UniqueEmail("deldr");
        var doctorName = $"Dr. Temp {Guid.NewGuid():N}"[..16];

        await LoginAsAdmin();
        await DoctorsPage.NavigateCreate();
        await DoctorsPage.CreateDoctor(doctorName, "ENT", "0917-333-2211", email, "Doctor123!");

        await DoctorsPage.NavigateIndex();
        await DoctorsPage.OpenDoctorAction(doctorName, "Delete");
        await DoctorsPage.ConfirmDelete();

        var notice = await DoctorsPage.GetFlashSuccess();
        notice.Should().Contain("Doctor was deleted.");

        var visible = await DoctorsPage.GetVisibleDoctorNames();
        visible.Should().NotContain(doctorName);
    }
}
