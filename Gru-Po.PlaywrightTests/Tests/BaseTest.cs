using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using GruPo.PlaywrightTests.Pages;
using GruPo.PlaywrightTests.Utils;

namespace GruPo.PlaywrightTests.Tests;

[NonParallelizable]
public class BaseTest : PageTest
{
    protected LoginPage LoginPage = null!;
    protected PatientsPage PatientsPage = null!;
    protected DoctorsPage DoctorsPage = null!;
    protected AppointmentsPage AppointmentsPage = null!;
    protected ConsultationsPage ConsultationsPage = null!;

    [SetUp]
    public void InitPages()
    {
        Page.Dialog += async (_, dialog) => await dialog.AcceptAsync();

        LoginPage = new LoginPage(Page);
        PatientsPage = new PatientsPage(Page);
        DoctorsPage = new DoctorsPage(Page);
        AppointmentsPage = new AppointmentsPage(Page);
        ConsultationsPage = new ConsultationsPage(Page);
    }

    protected async Task LoginAsAdmin()
    {
        await LoginPage.Navigate();
        await LoginPage.Login(TestConfig.AdminEmail, TestConfig.AdminPassword);
    }

    protected async Task LoginAsDoctor(string? email = null)
    {
        await LoginPage.Navigate();
        await LoginPage.Login(email ?? TestConfig.DoctorEmail, TestConfig.DoctorPassword);
    }

    protected async Task LoginAsPatient()
    {
        await LoginPage.Navigate();
        await LoginPage.Login(TestConfig.PatientEmail, TestConfig.PatientPassword);
    }
}
