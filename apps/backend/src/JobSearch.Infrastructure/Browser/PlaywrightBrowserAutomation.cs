using Microsoft.Playwright;

namespace JobSearch.Infrastructure.Browser;

public class PlaywrightBrowserAutomation : IBrowserAutomation, IAsyncDisposable
{
    // Isolated automation profile - log in once and sessions persist
    private static readonly string AutomationProfileDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".jobsearch-browser");

    private readonly SemaphoreSlim _initLock = new(1, 1);
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private IBrowserContext? _context;
    private bool _launchedByUs;

    public async Task<BrowserPage> NewPageAsync(CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync();
        var page = await _context!.NewPageAsync();
        await page.SetViewportSizeAsync(1920, 1080);
        return new BrowserPage(new PlaywrightPage(page));
    }

    public async Task<bool> IsConnectedAsync()
    {
        try
        {
            await EnsureConnectedAsync();
            return _browser?.IsConnected ?? _context?.Browser?.IsConnected ?? false;
        }
        catch
        {
            return false;
        }
    }

    public async Task<BrowserPage?> WaitForNewPageAsync(Func<Task> action, CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync();
        var newPageTask = _context!.WaitForPageAsync();
        await action();
        var newPage = await newPageTask;
        return newPage != null ? new BrowserPage(new PlaywrightPage(newPage)) : null;
    }

    private async Task EnsureConnectedAsync()
    {
        // Quick check without lock
        if (_browser?.IsConnected == true || _context?.Browser?.IsConnected == true)
            return;

        await _initLock.WaitAsync();
        try
        {
            // Double-check after acquiring lock
            if (_browser?.IsConnected == true || _context?.Browser?.IsConnected == true)
                return;

            _playwright = await Playwright.CreateAsync();

            Console.WriteLine("=== BROWSER AUTOMATION ===");
            Console.WriteLine($"Profile: {AutomationProfileDir}");

            try
            {
                // Launch Chrome with automation profile (copy of Profile 9)
                // IgnoreDefaultArgs removes flags that break cookie persistence
                _context = await _playwright.Chromium.LaunchPersistentContextAsync(
                    AutomationProfileDir,
                    new BrowserTypeLaunchPersistentContextOptions
                    {
                        Headless = false,
                        Channel = "chrome",
                        IgnoreDefaultArgs = [
                            "--enable-automation",
                            "--password-store=basic",
                            "--use-mock-keychain",
                            "--disable-extensions"
                        ],
                        Args = [
                            "--start-maximized",
                            "--disable-blink-features=AutomationControlled"
                        ],
                        ViewportSize = null
                    });
                _launchedByUs = true;

                Console.WriteLine($"Browser OK - Version: {_context.Browser?.Version}");
            }
            catch (PlaywrightException ex) when (ex.Message.Contains("Opening in existing browser session") ||
                                                  ex.Message.Contains("Target page, context or browser has been closed"))
            {
                _playwright?.Dispose();
                _playwright = null;
                throw new InvalidOperationException(
                    $"Chrome is already running with the automation profile at '{AutomationProfileDir}'. " +
                    "Please close all Chrome windows using this profile and try again.", ex);
            }
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task CloseBrowserAsync()
    {
        if (_context != null)
        {
            await _context.CloseAsync();
            _context = null;
        }

        if (_browser != null)
        {
            await _browser.CloseAsync();
            _browser = null;
        }

        _playwright?.Dispose();
        _playwright = null;
    }

    public async ValueTask DisposeAsync()
    {
        await _initLock.WaitAsync();
        try
        {
            if (_launchedByUs && _context != null)
            {
                await _context.CloseAsync();
            }

            _browser = null;
            _context = null;
            _playwright?.Dispose();
            _playwright = null;
        }
        finally
        {
            _initLock.Release();
            _initLock.Dispose();
        }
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

    public async Task PressKeyAsync(string selector, string key, CancellationToken cancellationToken = default) =>
        await page.PressAsync(selector, key);

    public async Task WaitForSelectorAsync(string selector, CancellationToken cancellationToken = default) =>
        await page.WaitForSelectorAsync(selector);

    public async Task WaitAsync(int milliseconds, CancellationToken cancellationToken = default) =>
        await page.WaitForTimeoutAsync(milliseconds);

    public async Task<bool> IsVisibleAsync(string selector, CancellationToken cancellationToken = default) =>
        await page.Locator(selector).IsVisibleAsync();

    public async Task<string?> GetTextContentAsync(string selector, CancellationToken cancellationToken = default) =>
        await page.Locator(selector).TextContentAsync();

    public async Task<int> CountAsync(string selector, CancellationToken cancellationToken = default) =>
        await page.Locator(selector).CountAsync();

    public async Task ClickNthAsync(string selector, int index, CancellationToken cancellationToken = default) =>
        await page.Locator(selector).Nth(index).ClickAsync();

    public Task<string> GetUrlAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(page.Url);

    public async Task SelectOptionAsync(string selector, string value, CancellationToken cancellationToken = default) =>
        await page.Locator(selector).SelectOptionAsync(value);

    public async Task<string?> GetAttributeAsync(string selector, string attribute, CancellationToken cancellationToken = default) =>
        await page.Locator(selector).GetAttributeAsync(attribute);

    public async Task<List<string>> GetAllTextContentsAsync(string selector, CancellationToken cancellationToken = default) =>
        (await page.Locator(selector).AllTextContentsAsync()).ToList();

    public async Task<string?> GetTextContentNthAsync(string selector, int index, CancellationToken cancellationToken = default) =>
        await page.Locator(selector).Nth(index).TextContentAsync();

    public async Task<bool> IsVisibleNthAsync(string selector, int index, CancellationToken cancellationToken = default) =>
        await page.Locator(selector).Nth(index).IsVisibleAsync();

    public async Task<int> CountNthAsync(string parentSelector, int parentIndex, string childSelector, CancellationToken cancellationToken = default) =>
        await page.Locator(parentSelector).Nth(parentIndex).Locator(childSelector).CountAsync();

    public async Task<List<string>> GetAllTextContentsNthAsync(string parentSelector, int parentIndex, string childSelector, CancellationToken cancellationToken = default) =>
        (await page.Locator(parentSelector).Nth(parentIndex).Locator(childSelector).AllTextContentsAsync()).ToList();

    public async Task FillNthAsync(string selector, int index, string value, CancellationToken cancellationToken = default) =>
        await page.Locator(selector).Nth(index).FillAsync(value);

    public async Task SelectOptionNthAsync(string selector, int index, string value, CancellationToken cancellationToken = default) =>
        await page.Locator(selector).Nth(index).SelectOptionAsync(value);

    public async Task<string?> GetInnerTextAsync(string selector, CancellationToken cancellationToken = default) =>
        await page.Locator(selector).InnerTextAsync();

    public async Task<string?> GetInnerTextNthAsync(string selector, int index, CancellationToken cancellationToken = default) =>
        await page.Locator(selector).Nth(index).InnerTextAsync();

    public async Task<List<string>> GetAllInnerTextsAsync(string selector, CancellationToken cancellationToken = default) =>
        (await page.Locator(selector).AllInnerTextsAsync()).ToList();

    public async Task<List<string>> GetAllInnerTextsNthAsync(string parentSelector, int parentIndex, string childSelector, CancellationToken cancellationToken = default) =>
        (await page.Locator(parentSelector).Nth(parentIndex).Locator(childSelector).AllInnerTextsAsync()).ToList();

    public async Task FillInsideNthAsync(string parentSelector, int parentIndex, string childSelector, string value, CancellationToken cancellationToken = default) =>
        await page.Locator(parentSelector).Nth(parentIndex).Locator(childSelector).FillAsync(value);

    public async Task SelectOptionInsideNthAsync(string parentSelector, int parentIndex, string childSelector, string value, CancellationToken cancellationToken = default) =>
        await page.Locator(parentSelector).Nth(parentIndex).Locator(childSelector).SelectOptionAsync(value);

    public async Task ClickInsideNthAsync(string parentSelector, int parentIndex, string childSelector, CancellationToken cancellationToken = default) =>
        await page.Locator(parentSelector).Nth(parentIndex).Locator(childSelector).ClickAsync();

    public async Task FillFirstInsideNthAsync(string parentSelector, int parentIndex, string childSelector, string value, CancellationToken cancellationToken = default) =>
        await page.Locator(parentSelector).Nth(parentIndex).Locator(childSelector).First.FillAsync(value);

    public async Task ClickFirstInsideNthAsync(string parentSelector, int parentIndex, string childSelector, CancellationToken cancellationToken = default) =>
        await page.Locator(parentSelector).Nth(parentIndex).Locator(childSelector).First.ClickAsync();

    public async Task<bool> IsVisibleFirstInsideNthAsync(string parentSelector, int parentIndex, string childSelector, CancellationToken cancellationToken = default) =>
        await page.Locator(parentSelector).Nth(parentIndex).Locator(childSelector).First.IsVisibleAsync();

    public async Task TypeHumanLikeFirstInsideNthAsync(string parentSelector, int parentIndex, string childSelector, string value, int minDelayMs = 30, int maxDelayMs = 100, CancellationToken cancellationToken = default)
    {
        var element = page.Locator(parentSelector).Nth(parentIndex).Locator(childSelector).First;
        var random = new Random();
        await element.ClickAsync();
        foreach (var c in value)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await element.PressSequentiallyAsync(c.ToString(), new() { Delay = 0 });
            var delay = random.Next(minDelayMs, maxDelayMs);
            await Task.Delay(delay, cancellationToken);
        }
    }

    public async Task TypeAsync(string selector, string value, int delayMs = 0, CancellationToken cancellationToken = default) =>
        await page.Locator(selector).PressSequentiallyAsync(value, new() { Delay = delayMs });

    public async Task<T> EvaluateAsync<T>(string expression, CancellationToken cancellationToken = default) =>
        await page.EvaluateAsync<T>(expression);

    public async Task EvaluateAsync(string expression, CancellationToken cancellationToken = default) =>
        await page.EvaluateAsync(expression);

    public async Task<List<string>> GetAllAttributeValuesAsync(string selector, string attribute, CancellationToken cancellationToken = default)
    {
        var elements = page.Locator(selector);
        var count = await elements.CountAsync();
        var values = new List<string>();
        for (var i = 0; i < count; i++)
        {
            var value = await elements.Nth(i).GetAttributeAsync(attribute);
            if (value != null)
                values.Add(value);
        }
        return values;
    }

    public async Task SetInputFilesAsync(string selector, string filePath, CancellationToken cancellationToken = default) =>
        await page.Locator(selector).SetInputFilesAsync(filePath);

    public async Task SetInputFilesAsync(string selector, byte[] fileContent, string fileName, CancellationToken cancellationToken = default)
    {
        var filePayload = new FilePayload
        {
            Name = fileName,
            MimeType = GetMimeType(fileName),
            Buffer = fileContent
        };
        await page.Locator(selector).SetInputFilesAsync(filePayload);
    }

    private static string GetMimeType(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension switch
        {
            ".pdf" => "application/pdf",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".odt" => "application/vnd.oasis.opendocument.text",
            ".rtf" => "application/rtf",
            _ => "application/octet-stream"
        };
    }

    public async ValueTask DisposeAsync() => await page.CloseAsync();
}
