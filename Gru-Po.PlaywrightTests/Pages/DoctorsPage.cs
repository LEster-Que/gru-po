using Microsoft.Playwright;

namespace GruPo.PlaywrightTests.Pages;

public class DoctorsPage : BasePage
{
    public DoctorsPage(IPage page) : base(page) { }

    public async Task NavigateIndex() => await NavigateTo("/Doctors");
    public async Task NavigateCreate() => await NavigateTo("/Doctors/Create");

    public async Task SearchBySpecialization(string specialization)
    {
        await Page.Locator("input[name='specialization']").FillAsync(specialization);
        await Page.Locator("form.toolbar button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task<IReadOnlyList<string>> GetVisibleDoctorNames() =>
        await Page.Locator(".doc-card .doc-name").AllInnerTextsAsync();

    public async Task CreateDoctor(
        string fullName,
        string specialization,
        string phone,
        string email,
        string password,
        bool isActive = true)
    {
        await Page.Locator("#FullName").FillAsync(fullName);
        await Page.Locator("#Specialization").FillAsync(specialization);
        await Page.Locator("#Phone").FillAsync(phone);

        var activeCheckbox = Page.Locator("#IsActive");
        if (await activeCheckbox.IsCheckedAsync() != isActive)
            await activeCheckbox.SetCheckedAsync(isActive);

        await Page.Locator("#Email").FillAsync(email);
        await Page.Locator("#Password").FillAsync(password);
        await Page.Locator("#main form button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task AddScheduleSlot(string day, string startTime, string endTime)
    {
        await Page.Locator("#day").SelectOptionAsync(day);
        await Page.Locator("#start").FillAsync(startTime);
        await Page.Locator("#end").FillAsync(endTime);
        await Page.Locator("#main form button[type='submit']", new() { HasTextString = "Add" }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task OpenDoctorAction(string doctorName, string actionText)
    {
        var card = Page.Locator(".doc-card").Filter(new() { HasTextString = doctorName }).First;
        await card.Locator(".doc-foot a", new() { HasTextString = actionText }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task ConfirmDelete()
    {
        await Page.Locator("#main form button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task ShowFreeTimesForDate(string dateInput)
    {
        await Page.Locator("#date").FillAsync(dateInput);
        await Page.Locator("form.toolbar button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task<IReadOnlyList<string>> GetOpenSlotTexts() =>
        await Page.Locator(".chips .chip").AllInnerTextsAsync();

    public async Task SetActiveAndSave(bool isActive)
    {
        var activeCheckbox = Page.Locator("#IsActive");
        if (await activeCheckbox.IsCheckedAsync() != isActive)
            await activeCheckbox.SetCheckedAsync(isActive);
        await Page.Locator("#main form button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }
}
