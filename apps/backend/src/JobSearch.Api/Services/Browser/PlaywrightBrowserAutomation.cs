using Microsoft.Playwright;

namespace JobSearch.Api.Services.Browser;

public class PlaywrightBrowserAutomation : IBrowserAutomation, IAsyncDisposable
{
    private const string ChromeDebugUrl = "http://localhost:9222";

    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private IBrowserContext? _context;

    public async Task<BrowserPage> NewPageAsync(CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync();
        var page = await _context!.NewPageAsync();
        return new BrowserPage(new PlaywrightPage(page));
    }

    public async Task<bool> IsConnectedAsync()
    {
        try
        {
            await EnsureConnectedAsync();
            return _browser?.IsConnected ?? false;
        }
        catch
        {
            return false;
        }
    }

    private async Task EnsureConnectedAsync()
    {
        if (_browser?.IsConnected == true)
            return;

        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.ConnectOverCDPAsync(ChromeDebugUrl);
        _context = _browser.Contexts[0];
    }

    public async ValueTask DisposeAsync()
    {
        if (_browser != null)
        {
            await _browser.CloseAsync();
            _browser = null;
        }

        _playwright?.Dispose();
        _playwright = null;
    }
}

internal class PlaywrightPage(IPage page) : IBrowserPage
{
    public async Task NavigateAsync(string url, CancellationToken cancellationToken = default) =>
        await page.GotoAsync(url);

    public async Task<string> GetTitleAsync(CancellationToken cancellationToken = default) =>
        await page.TitleAsync();

    public async Task FillAsync(string selector, string value, CancellationToken cancellationToken = default) =>
        await page.FillAsync(selector, value);

    public async Task ClickAsync(string selector, CancellationToken cancellationToken = default) =>
        await page.ClickAsync(selector);

    public async Task WaitForSelectorAsync(string selector, CancellationToken cancellationToken = default) =>
        await page.WaitForSelectorAsync(selector);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
