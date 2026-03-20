using JobSearch.Infrastructure.Browser;

namespace JobSearch.Api.Features.Debug.TestBrowserConnection;

public static class Endpoint
{
    public static void MapTestBrowserConnectionEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/debug/test-browser", async (
            IBrowserAutomation browser,
            CancellationToken cancellationToken) =>
        {
            var logs = new List<string>();

            void Log(string msg)
            {
                var line = $"[{DateTime.Now:HH:mm:ss}] {msg}";
                logs.Add(line);
                Console.WriteLine(line);
            }

            try
            {
                Log("Checking browser connection...");
                var isConnected = await browser.IsConnectedAsync();
                Log($"Connected: {isConnected}");

                Log("Creating new page...");
                await using var page = await browser.NewPageAsync(cancellationToken);

                Log("Navigating to cryptojobslist.com...");
                await page.NavigateAsync("https://cryptojobslist.com/", cancellationToken);
                await page.WaitAsync(3000, cancellationToken);

                var url = await page.GetUrlAsync(cancellationToken);
                Log($"Current URL: {url}");

                var title = await page.GetTitleAsync(cancellationToken);
                Log($"Page title: {title}");

                // Check if Cloudflare is blocking
                var bodyText = await page.GetTextContentAsync("body", cancellationToken);
                var isBlocked = bodyText?.Contains("Just a moment") == true ||
                               bodyText?.Contains("Checking your browser") == true ||
                               bodyText?.Contains("Cloudflare") == true;

                Log($"Cloudflare blocked: {isBlocked}");

                if (!isBlocked)
                {
                    // Try to count job rows
                    var jobCount = await page.CountAsync("tr[role='button']", cancellationToken);
                    Log($"Job rows found: {jobCount}");
                }

                return Results.Ok(new TestBrowserResponse(
                    Success: !isBlocked,
                    IsBlocked: isBlocked,
                    Url: url,
                    Title: title,
                    Logs: logs,
                    Jobs: null
                ));
            }
            catch (Exception ex)
            {
                Log($"ERROR: {ex.Message}");
                return Results.Ok(new TestBrowserResponse(
                    Success: false,
                    IsBlocked: false,
                    Url: null,
                    Title: null,
                    Logs: logs,
                    Jobs: null
                ));
            }
        })
        .WithName("TestBrowserConnection")
        .WithTags("Debug")
        .Produces<TestBrowserResponse>();

        // Endpoint para scrapear CryptoJobsList
        app.MapGet("/api/debug/test-cryptojobs", async (
            IBrowserAutomation browser,
            CancellationToken cancellationToken) =>
        {
            var logs = new List<string>();
            var jobs = new List<JobInfo>();

            void Log(string msg)
            {
                var line = $"[{DateTime.Now:HH:mm:ss}] {msg}";
                logs.Add(line);
                Console.WriteLine(line);
            }

            try
            {
                Log("Creating new page...");
                await using var page = await browser.NewPageAsync(cancellationToken);

                Log("Navigating to cryptojobslist.com...");
                await page.NavigateAsync("https://cryptojobslist.com/", cancellationToken);
                await page.WaitAsync(3000, cancellationToken);

                var jobCount = await page.CountAsync("tr[role='button']", cancellationToken);
                Log($"Found {jobCount} job rows");

                var maxJobs = Math.Min(jobCount, 5);

                for (int i = 0; i < maxJobs; i++)
                {
                    try
                    {
                        var title = await page.GetTextContentNthAsync("a.job-title-text", i, cancellationToken);
                        var company = await page.GetTextContentNthAsync("a.job-company-name-text", i, cancellationToken);
                        var tags = await page.GetAllTextContentsNthAsync("tr[role='button']", i, ".job-tags .category", cancellationToken);
                        var postedTime = await page.GetTextContentNthAsync(".job-time-since-creation", i, cancellationToken);

                        Log($"[{i + 1}] {title?.Trim()} @ {company?.Trim()}");

                        // Click on the row
                        await page.ClickNthAsync("tr[role='button']", i, cancellationToken);
                        await page.WaitAsync(1500, cancellationToken);

                        // Try to get description from panel
                        string? description = null;
                        try
                        {
                            description = await page.GetTextContentAsync(".job-description, [class*='description']", cancellationToken);
                            if (description?.Length > 300)
                                description = description.Substring(0, 300) + "...";
                        }
                        catch { }

                        jobs.Add(new JobInfo(
                            Title: title?.Trim() ?? "N/A",
                            Company: company?.Trim(),
                            Tags: string.Join(", ", tags),
                            PostedTime: postedTime?.Trim(),
                            Description: description
                        ));
                    }
                    catch (Exception ex)
                    {
                        Log($"Error on job {i + 1}: {ex.Message}");
                    }
                }

                Log($"Scraped {jobs.Count} jobs successfully");

                return Results.Ok(new TestBrowserResponse(
                    Success: true,
                    IsBlocked: false,
                    Url: "https://cryptojobslist.com/",
                    Title: "CryptoJobsList",
                    Logs: logs,
                    Jobs: jobs
                ));
            }
            catch (Exception ex)
            {
                Log($"ERROR: {ex.Message}");
                return Results.Ok(new TestBrowserResponse(
                    Success: false,
                    IsBlocked: false,
                    Url: null,
                    Title: null,
                    Logs: logs,
                    Jobs: jobs
                ));
            }
        })
        .WithName("TestCryptoJobs")
        .WithTags("Debug")
        .Produces<TestBrowserResponse>();
    }
}

public record TestBrowserResponse(
    bool Success,
    bool IsBlocked,
    string? Url,
    string? Title,
    List<string> Logs,
    List<JobInfo>? Jobs);

public record JobInfo(
    string Title,
    string? Company,
    string? Tags,
    string? PostedTime,
    string? Description);
