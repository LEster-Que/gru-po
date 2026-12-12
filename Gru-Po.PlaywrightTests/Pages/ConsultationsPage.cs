using Microsoft.Playwright;

namespace GruPo.PlaywrightTests.Pages;

public class ConsultationsPage : BasePage
{
    public ConsultationsPage(IPage page) : base(page) { }

    public async Task NavigateIndex() => await NavigateTo("/Consultations");
    public async Task NavigateCreate() => await NavigateTo("/Consultations/Create");

    public async Task<IReadOnlyList<string>> GetAppointmentOptionTexts() =>
        await Page.Locator("#AppointmentId option").AllInnerTextsAsync();

    public async Task CreateConsultation(string appointmentOptionContains, string diagnosis, string treatmentNotes, string? consultationDateTimeLocal = null)
    {
        var options = await Page.Locator("#AppointmentId option").AllAsync();
        string? targetValue = null;
        foreach (var opt in options)
        {
            var text = await opt.InnerTextAsync();
            if (text.Contains(appointmentOptionContains, StringComparison.OrdinalIgnoreCase))
            {
                targetValue = await opt.GetAttributeAsync("value");
                break;
            }
        }

        if (string.IsNullOrEmpty(targetValue))
            throw new InvalidOperationException($"No consultation appointment option containing '{appointmentOptionContains}' was found.");

        await Page.Locator("#AppointmentId").SelectOptionAsync(targetValue);
        if (consultationDateTimeLocal != null)
            await Page.Locator("#ConsultationDate").FillAsync(consultationDateTimeLocal);
        await Page.Locator("#Diagnosis").FillAsync(diagnosis);
        await Page.Locator("#TreatmentNotes").FillAsync(treatmentNotes);
        await Page.Locator("#main form button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task ClickEditOnDetails()
    {
        await Page.Locator(".page-actions a", new() { HasTextString = "Edit" }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task ClickViewAppointmentOnDetails()
    {
        await Page.Locator(".page-actions a", new() { HasTextString = "View appointment" }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task EditConsultation(string diagnosis, string treatmentNotes)
    {
        await Page.Locator("#Diagnosis").FillAsync(diagnosis);
        await Page.Locator("#TreatmentNotes").FillAsync(treatmentNotes);
        await Page.Locator("#main form button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }
}
