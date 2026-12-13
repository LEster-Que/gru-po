using FluentAssertions;
using NUnit.Framework;
using GruPo.PlaywrightTests.Utils;

namespace GruPo.PlaywrightTests.Tests.Patients;

[TestFixture]
[Category("F-01 Patient Management")]
public class PatientManagementTests : BaseTest
{
    [Test]
    [Description("TC-01 (PAT-1): Add a patient with valid information")]
    public async Task TC01_AddPatient_WithValidInformation_CreatesRecord()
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
    }

    [Test]
    [Description("TC-02 (PAT-7): Add a patient with a date of birth of tomorrow")]
    public async Task TC02_AddPatient_WithTomorrowDob_IsRejected()
    {
        await LoginAsAdmin();
        await PatientsPage.NavigateCreate();

        await PatientsPage.FillPatientForm(
            fullName: "Invalid Dob Patient",
            dateOfBirth: TestData.ToDateInput(DateTime.Today.AddDays(1)),
            gender: "Male",
            phone: "0918-555-0102");
        await PatientsPage.SubmitForm();

        var error = await PatientsPage.GetValidationSummary();
        error.Should().Contain("Date of birth cannot be in the future.");
    }

    [Test]
    [Description("TC-03 (PAT-2): Update a patient's phone number")]
    public async Task TC03_UpdatePatientPhoneNumber_MatchesNewValue()
    {
        var name = $"Edit Patient {Guid.NewGuid():N}"[..20];
        await LoginAsAdmin();
        await PatientsPage.NavigateCreate();
        await PatientsPage.FillPatientForm(name, "1988-03-10", "Male", "0918-111-0001", "Old Address", "Initial note");
        await PatientsPage.SubmitForm();

        await PatientsPage.ClickEditOnDetails();
        await PatientsPage.FillPatientForm(name, "1988-03-10", "Male", "0918-999-8888", "Old Address", "Initial note");
        await PatientsPage.SubmitForm();

        var notice = await PatientsPage.GetFlashSuccess();
        notice.Should().Contain("Patient was updated.");
        (await PatientsPage.GetMainContentText()).Should().Contain("0918-999-8888");
    }

    [Test]
    [Description("TC-04 (PAT-3): Search patients using part of a name")]
    public async Task TC04_SearchPatients_UsingPartOfName_ListsOnlyMatching()
    {
        await LoginAsAdmin();
        await PatientsPage.NavigateIndex();

        await PatientsPage.Search("Guing");
        var names = await PatientsPage.GetVisiblePatientNames();
        names.Should().Contain("GuingGuing Poste");
        names.Should().NotContain("Mark Reyes Julian");
    }

    [Test]
    [Description("TC-05 (PAT-4): Delete a patient who has a consultation record")]
    public async Task TC05_DeletePatientWithConsultationRecord_IsRejected()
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
}
