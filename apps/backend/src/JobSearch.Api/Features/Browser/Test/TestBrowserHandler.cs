using System.Diagnostics;
using JobSearch.Api.Interfaces;
using Microsoft.Playwright;

namespace JobSearch.Api.Features.Browser.Test;

public class TestBrowserHandler(IStructuredLogger<TestBrowserHandler> logger)
    : IRequestHandler<TestBrowserCommand, IResult>
{
    public async Task<IResult> OnHandle(TestBrowserCommand request, CancellationToken cancellationToken)
    {
        logger.LogInformationEvent(
            "Browser",
            "google_search_started",
            ("searchTerm", request.SearchTerm));

        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var playwright = await Playwright.CreateAsync();

            // Conectar a Chrome corriendo con --remote-debugging-port=9222
            // Para iniciar Chrome así: /Applications/Google\ Chrome.app/Contents/MacOS/Google\ Chrome --remote-debugging-port=9222
            var browser = await playwright.Chromium.ConnectOverCDPAsync("http://localhost:9222");
            var context = browser.Contexts[0];
            var page = await context.NewPageAsync();

            // Go to Google
            await page.GotoAsync("https://www.google.com", new PageGotoOptions
            {
                WaitUntil = WaitUntilState.NetworkIdle,
                Timeout = 30000
            });

            // Accept cookies if dialog appears (for EU users)
            try
            {
                var acceptButton = page.GetByRole(AriaRole.Button, new() { Name = "Aceptar todo" });
                if (await acceptButton.IsVisibleAsync())
                    await acceptButton.ClickAsync();
            }
            catch
            {
                // Cookie dialog might not appear, continue
            }

            // Type search term and press Enter
            var searchBox = page.GetByRole(AriaRole.Combobox, new() { Name = "Buscar" });
            if (!await searchBox.IsVisibleAsync())
                searchBox = page.Locator("textarea[name='q'], input[name='q']").First;

            await searchBox.FillAsync(request.SearchTerm);
            await searchBox.PressAsync("Enter");

            // Wait for results
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            // Get first result - Google search results are in <a> tags with h3 inside
            var firstResult = page.Locator("div#search a:has(h3)").First;
            await firstResult.WaitForAsync(new() { Timeout = 10000 });

            var firstResultUrl = await firstResult.GetAttributeAsync("href") ?? "No URL found";
            var firstResultTitle = await firstResult.Locator("h3").First.TextContentAsync() ?? "No title found";

            // Take screenshot
            var screenshotBytes = await page.ScreenshotAsync(new PageScreenshotOptions
            {
                Type = ScreenshotType.Png,
                FullPage = false
            });
            var screenshotBase64 = Convert.ToBase64String(screenshotBytes);

            stopwatch.Stop();

            logger.LogInformationEvent(
                "Browser",
                "google_search_completed",
                ("searchTerm", request.SearchTerm),
                ("firstResultTitle", firstResultTitle),
                ("firstResultUrl", firstResultUrl),
                ("loadTimeMs", stopwatch.ElapsedMilliseconds));

            await context.CloseAsync();

            var result = new TestBrowserResponse(
                SearchTerm: request.SearchTerm,
                FirstResultTitle: firstResultTitle,
                FirstResultUrl: firstResultUrl,
                Screenshot: $"data:image/png;base64,{screenshotBase64}",
                LoadTimeMs: stopwatch.ElapsedMilliseconds,
                Timestamp: DateTime.UtcNow);

            return Results.Ok(result);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            logger.LogErrorEvent(
                ex,
                "Browser",
                "google_search_failed",
                ("searchTerm", request.SearchTerm),
                ("loadTimeMs", stopwatch.ElapsedMilliseconds));

            return Results.Problem(
                title: "Google search failed",
                detail: ex.Message,
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
