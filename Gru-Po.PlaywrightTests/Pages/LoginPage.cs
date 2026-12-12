using Microsoft.Playwright;

namespace GruPo.PlaywrightTests.Pages;

public class LoginPage : BasePage
{
    private ILocator EmailInput => Page.Locator("#Email");
    private ILocator PasswordInput => Page.Locator("#Password");
    private ILocator SubmitButton => Page.Locator("form button[type='submit']");

    public LoginPage(IPage page) : base(page) { }

    public async Task Navigate() => await NavigateTo("/Account/Login");

    public async Task Login(string email, string password)
    {
        await EmailInput.FillAsync(email);
        await PasswordInput.FillAsync(password);
        await SubmitButton.ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }
}
