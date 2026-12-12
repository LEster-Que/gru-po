using Microsoft.Playwright;
using GruPo.PlaywrightTests.Utils;

namespace GruPo.PlaywrightTests.Pages;

public abstract class BasePage
{
    protected readonly IPage Page;

    protected BasePage(IPage page)
    {
        Page = page;
        Page.SetDefaultTimeout(TestConfig.DefaultTimeout);
    }

    public async Task NavigateTo(string relativePath)
    {
        var path = relativePath.StartsWith('/') ? relativePath : "/" + relativePath;
        await Page.GotoAsync($"{TestConfig.BaseUrl}{path}");
    }

    public string CurrentUrl => Page.Url;

    public async Task<string> GetPageTitle() => await Page.Locator("h1").First.InnerTextAsync();

    public async Task<string> GetFlashSuccess()
    {
        var flash = Page.Locator(".flash-ok");
        await flash.WaitForAsync();
        return await flash.InnerTextAsync();
    }

    public async Task<string> GetFlashError()
    {
        var flash = Page.Locator(".flash-err");
        await flash.WaitForAsync();
        return await flash.InnerTextAsync();
    }

    public async Task<string> GetValidationSummary()
    {
        var summary = Page.Locator(".validation-summary-errors");
        await summary.WaitForAsync();
        return await summary.InnerTextAsync();
    }

    public async Task<string> GetMainContentText() =>
        await Page.Locator("#main").InnerTextAsync();

    public async Task<string> GetSidebarUserRole() =>
        await Page.Locator(".rail-user .role").InnerTextAsync();

    public async Task<string> GetSidebarUserName() =>
        await Page.Locator(".rail-user .name").InnerTextAsync();

    public async Task Logout()
    {
        await Page.Locator("form[action*='Logout'] button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task<byte[]> TakeScreenshot(string? name = null)
    {
        if (name != null)
            Directory.CreateDirectory("screenshots");

        return await Page.ScreenshotAsync(new PageScreenshotOptions
        {
            FullPage = true,
            Path = name != null ? $"screenshots/{name}.png" : null
        });
    }
}
