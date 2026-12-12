using Microsoft.Playwright;

namespace GruPo.PlaywrightTests.Pages;

public class PatientsPage : BasePage
{
    public PatientsPage(IPage page) : base(page) { }

    public async Task NavigateIndex() => await NavigateTo("/Patients");
    public async Task NavigateCreate() => await NavigateTo("/Patients/Create");
    public async Task NavigateMine() => await NavigateTo("/Patients/Mine");

    public async Task Search(string query)
    {
        await Page.Locator("input[name='search']").FillAsync(query);
        await Page.Locator("form.toolbar button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task<IReadOnlyList<string>> GetVisiblePatientNames() =>
        await Page.Locator("table.data-table tbody tr td:first-child a").AllInnerTextsAsync();

    public async Task OpenPatientDetails(string fullName)
    {
        await Page.Locator("table.data-table tbody tr td:first-child a", new() { HasTextString = fullName }).First.ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task FillPatientForm(
        string fullName,
        string dateOfBirth,
        string gender,
        string phone,
        string? address = null,
        string? notes = null)
    {
        await Page.Locator("#FullName").FillAsync(fullName);
        await Page.Locator("#DateOfBirth").FillAsync(dateOfBirth);
        await Page.Locator("#Gender").SelectOptionAsync(gender);
        await Page.Locator("#Phone").FillAsync(phone);
        if (address != null)
            await Page.Locator("#Address").FillAsync(address);
        if (notes != null)
            await Page.Locator("#Notes").FillAsync(notes);
    }

    public async Task SubmitForm()
    {
        await Page.Locator("#main form button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task ClickEditOnDetails()
    {
        await Page.Locator(".page-actions a", new() { HasTextString = "Edit" }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task ClickDeleteOnDetails()
    {
        await Page.Locator(".page-actions a", new() { HasTextString = "Delete" }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task ConfirmDelete()
    {
        await Page.Locator("#main form button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task<string> GetFieldValue(string selector) =>
        await Page.Locator(selector).InputValueAsync();
}
