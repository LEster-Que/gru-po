using Microsoft.Playwright;

namespace GruPo.PlaywrightTests.Pages;

public class AppointmentsPage : BasePage
{
    public AppointmentsPage(IPage page) : base(page) { }

    public async Task NavigateIndex(string? status = null) =>
        await NavigateTo(status == null ? "/Appointments" : $"/Appointments?status={status}");

    public async Task NavigateCreate() => await NavigateTo("/Appointments/Create");

    public async Task FillAppointmentForm(string doctorOptionLabelOrValue, string dateTimeLocal, string reason, bool byLabel = true)
    {
        if (byLabel)
            await Page.Locator("#DoctorId").SelectOptionAsync(new SelectOptionValue { Label = doctorOptionLabelOrValue });
        else
            await Page.Locator("#DoctorId").SelectOptionAsync(doctorOptionLabelOrValue);

        await Page.Locator("#AppointmentDate").FillAsync(dateTimeLocal);
        await Page.Locator("#Reason").FillAsync(reason);
    }

    public async Task SubmitForm()
    {
        await Page.Locator("#main form button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task<int> GetSummaryCount(string statusLabel)
    {
        var card = Page.Locator($".sum-card.sum-{statusLabel} .n");
        var text = await card.InnerTextAsync();
        return int.Parse(text.Trim());
    }

    public async Task OpenByReason(string reasonText)
    {
        var slip = Page.Locator("#main a.slip").Filter(new() { HasTextString = reasonText });
        if (await slip.CountAsync() > 0)
        {
            await slip.First.ClickAsync();
        }
        else
        {
            var row = Page.Locator("#main tr").Filter(new() { HasTextString = reasonText }).First;
            await row.Locator("a", new() { HasTextString = "Open" }).ClickAsync();
        }
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task<string> GetStatusBadgeText() =>
        await Page.Locator(".page-head .badge, .page-head .status, .facts dd .badge, .facts dd span").First.InnerTextAsync();

    public async Task ClickActionButton(string buttonText)
    {
        await Page.Locator(".action-bar button", new() { HasTextString = buttonText }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task ClickActionLink(string linkText)
    {
        await Page.Locator(".action-bar a", new() { HasTextString = linkText }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task Reschedule(string doctorLabel, string newDateTimeLocal)
    {
        await Page.Locator("#DoctorId").SelectOptionAsync(new SelectOptionValue { Label = doctorLabel });
        await Page.Locator("#AppointmentDate").FillAsync(newDateTimeLocal);
        await SubmitForm();
    }

    public async Task<IReadOnlyList<string>> GetVisibleStatusBadges() =>
        await Page.Locator("#main table.data-table tbody tr td:nth-child(5), #main .slip .status").AllInnerTextsAsync();

    public async Task<IReadOnlyList<string>> GetVisibleSlipReasons() =>
        await Page.Locator("#main .slip .reason").AllInnerTextsAsync();

    public async Task<string> GetActionsPanelText() =>
        await Page.Locator("#main .col-lg-5 .panel").InnerTextAsync();
}
