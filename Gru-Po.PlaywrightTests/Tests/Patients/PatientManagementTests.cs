using FluentAssertions;
using NUnit.Framework;
using GruPo.PlaywrightTests.Utils;

namespace GruPo.PlaywrightTests.Tests.Patients;

[TestFixture]
[Category("Patients")]
public class PatientManagementTests : BaseTest
{
    [Test]
    [Description("TC-PAT-01: Admin creates a new patient record and details are persisted accurately")]
    public async Task Admin_CreatesPatient_DisplaysAccurateDetails()
    {
        var name = $"Test Patient {Guid.NewGuid():N}"[..20];
        await LoginAsAdmin();
        await PatientsPage.NavigateCreate();

        await PatientsPage.FillPatientForm(
            fullName: name,
            dateOfBirth: "1992-07-20",
            gender: "Female",
            phone: "0918-555-0101",
            address: "Mandaue City",
            notes: "No known allergies.");
        await PatientsPage.SubmitForm();

        var notice = await PatientsPage.GetFlashSuccess();
        notice.Should().Contain($"Patient {name} was added.");

        var body = await PatientsPage.GetMainContentText();
        body.Should().Contain(name);
        body.Should().Contain("0918-555-0101");
        body.Should().Contain("Mandaue City");
        body.Should().Contain("No known allergies.");
    }

    [Test]
    [Description("TC-PAT-02: Creating a patient with a future date of birth is rejected")]
    public async Task Admin_CreatePatientWithFutureDob_IsRejected()
    {
        await LoginAsAdmin();
        await PatientsPage.NavigateCreate();

        await PatientsPage.FillPatientForm(
            fullName: "Invalid Dob Patient",
            dateOfBirth: TestData.ToDateInput(DateTime.Today.AddDays(2)),
            gender: "Male",
            phone: "0918-555-0102");
        await PatientsPage.SubmitForm();

        var error = await PatientsPage.GetValidationSummary();
        error.Should().Contain("Date of birth cannot be in the future.");
    }

    [Test]
    [Description("TC-PAT-03: Admin searches patients by name and phone number")]
    public async Task Admin_SearchesPatientsByNameAndPhone_FiltersCorrectly()
    {
        await LoginAsAdmin();
        await PatientsPage.NavigateIndex();

        await PatientsPage.Search("GuingGuing");
        var byName = await PatientsPage.GetVisiblePatientNames();
        byName.Should().Contain("GuingGuing Poste");
        byName.Should().NotContain("Mark Reyes Julian");

        await PatientsPage.Search("0920-555-6666");
        var byPhone = await PatientsPage.GetVisiblePatientNames();
        byPhone.Should().Contain("Mark Reyes Julian");
        byPhone.Should().NotContain("GuingGuing Poste");
    }

    [Test]
    [Description("TC-PAT-04: Admin updates an existing patient record")]
    public async Task Admin_UpdatesPatient_PersistsChanges()
    {
        var name = $"Edit Patient {Guid.NewGuid():N}"[..20];
        await LoginAsAdmin();
        await PatientsPage.NavigateCreate();
        await PatientsPage.FillPatientForm(name, "1988-03-10", "Male", "0918-111-0001", "Old Address", "Initial note");
        await PatientsPage.SubmitForm();

        await PatientsPage.ClickEditOnDetails();
        await PatientsPage.FillPatientForm(name, "1988-03-10", "Male", "0918-999-8888", "Updated Address", "Updated note");
        await PatientsPage.SubmitForm();

        var notice = await PatientsPage.GetFlashSuccess();
        notice.Should().Contain("Patient was updated.");

        var body = await PatientsPage.GetMainContentText();
        body.Should().Contain("0918-999-8888");
        body.Should().Contain("Updated Address");
        body.Should().Contain("Updated note");
    }

    [Test]
    [Description("TC-PAT-05: Admin deletes a patient who has no consultation records")]
    public async Task Admin_DeletesPatientWithoutConsultations_RemovesRecord()
    {
        var name = $"Delete Patient {Guid.NewGuid():N}"[..22];
        await LoginAsAdmin();
        await PatientsPage.NavigateCreate();
        await PatientsPage.FillPatientForm(name, "1994-09-01", "Female", "0918-222-3333");
        await PatientsPage.SubmitForm();

        await PatientsPage.ClickDeleteOnDetails();
        await PatientsPage.ConfirmDelete();

        var notice = await PatientsPage.GetFlashSuccess();
        notice.Should().Contain("Patient was deleted.");

        var names = await PatientsPage.GetVisiblePatientNames();
        names.Should().NotContain(name);
    }

    [Test]
    [Description("TC-PAT-06: Admin cannot delete a patient who has existing consultation records")]
    public async Task Admin_DeletePatientWithConsultations_IsBlocked()
    {
        await LoginAsAdmin();
        await PatientsPage.NavigateIndex();
        await PatientsPage.OpenPatientDetails("James Desuyo");

        await PatientsPage.ClickDeleteOnDetails();
        await PatientsPage.ConfirmDelete();

        var warning = await PatientsPage.GetFlashError();
        warning.Should().Contain("This patient has consultation records, which are kept, so the patient cannot be deleted.");
        (await PatientsPage.GetMainContentText()).Should().Contain("James Desuyo");
    }

    [Test]
    [Description("TC-PAT-07: Patient updates own profile and doctor only sees assigned patients")]
    public async Task Patient_UpdatesOwnProfile_And_DoctorSeesOnlyAssignedPatients()
    {
        await LoginAsPatient();
        await PatientsPage.NavigateMine();
        await PatientsPage.FillPatientForm("James Desuyo", "1990-05-14", "Male", "0912-345-6789", "Liloan Updated", "Allergic to her.");
        await PatientsPage.SubmitForm();

        var notice = await PatientsPage.GetFlashSuccess();
        notice.Should().Contain("Your details were updated.");
        (await PatientsPage.GetFieldValue("#Address")).Should().Be("Liloan Updated");

        await PatientsPage.Logout();
        await LoginAsDoctor(TestConfig.DoctorEmail);
        await PatientsPage.NavigateIndex();

        var visibleToDoctor = await PatientsPage.GetVisiblePatientNames();
        visibleToDoctor.Should().Contain("James Desuyo");
        visibleToDoctor.Should().NotContain("Mark Reyes Julian");
    }
}
