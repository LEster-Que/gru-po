using FluentAssertions;
using NUnit.Framework;
using GruPo.PlaywrightTests.Utils;

namespace GruPo.PlaywrightTests.Tests.Doctors;

[TestFixture]
[Category("F-02 Doctor Management")]
public class DoctorManagementTests : BaseTest
{
    [Test]
    [Description("TC-06 (DOC-1): Add a doctor with valid information")]
    public async Task TC06_AddDoctor_WithValidInformation_OpensSchedulePage()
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
    }

    [Test]
    [Description("TC-07 (DOC-2): Add a doctor with an existing email")]
    public async Task TC07_AddDoctor_WithExistingEmail_IsRejected()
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
    [Description("TC-08 (DOC-6): Save a window with equal start and end times")]
    public async Task TC08_SaveScheduleWindow_WithEqualStartAndEndTimes_IsRejected()
    {
        var email = TestData.UniqueEmail("eqtime");
        var doctorName = $"Dr. Equal {Guid.NewGuid():N}"[..16];

        await LoginAsAdmin();
        await DoctorsPage.NavigateCreate();
        await DoctorsPage.CreateDoctor(doctorName, "Neurology", "0917-444-5566", email, "Doctor123!");

        await DoctorsPage.AddScheduleSlot("Monday", "09:00", "09:00");
        var error = await DoctorsPage.GetFlashError();
        error.Should().Contain("end time must be after the start time");
    }

    [Test]
    [Description("TC-09 (DOC-8): View free times for a doctor working 10:00 AM to 4:00 PM")]
    public async Task TC09_ViewFreeTimes_DoctorWorking10To4_LastSlotIs330Pm()
    {
        var openWorkday = TestData.ToDateInput(TestData.FutureWorkday(10));

        await LoginAsPatient();
        await DoctorsPage.NavigateIndex();
        await DoctorsPage.OpenDoctorAction("Dr. Chauncy", "Details and free times");

        await DoctorsPage.ShowFreeTimesForDate(openWorkday);
        var slots = await DoctorsPage.GetOpenSlotTexts();

        slots.Should().NotBeEmpty();
        slots.Last().Trim().Should().BeEquivalentTo("3:30 PM");
        slots.Should().NotContain(s => s.Trim().Equals("4:00 PM", StringComparison.OrdinalIgnoreCase));
    }

    [Test]
    [Description("TC-10 (DOC-3): Mark a doctor inactive and open the free times")]
    public async Task TC10_InactiveDoctor_ShowsNoFreeTimes()
    {
        var email = TestData.UniqueEmail("inactive");
        var doctorName = $"Dr. Inactive {Guid.NewGuid():N}"[..18];
        var nextMonday = TestData.ToDateInput(TestData.NextDayOfWeek(DayOfWeek.Monday));

        await LoginAsAdmin();
        await DoctorsPage.NavigateCreate();
        await DoctorsPage.CreateDoctor(doctorName, "Dermatology", "0917-555-7788", email, "Doctor123!");
        await DoctorsPage.AddScheduleSlot("Monday", "09:00", "12:00");

        await DoctorsPage.NavigateIndex();
        await DoctorsPage.OpenDoctorAction(doctorName, "Edit");
        await DoctorsPage.SetActiveAndSave(isActive: false);

        await DoctorsPage.ShowFreeTimesForDate(nextMonday);
        var slots = await DoctorsPage.GetOpenSlotTexts();
        slots.Should().BeEmpty();
        (await DoctorsPage.GetMainContentText()).Should().Contain("No free times.");
    }
}
