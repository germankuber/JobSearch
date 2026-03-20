using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.Logging;
using Microsoft.Playwright;

namespace JobSearch.BackgroundServices.JobAlerts.Providers;

public partial class RemoteOKApiProvider(
    IStructuredLogger<RemoteOKApiProvider> logger) : IJobFetchProvider
{
    private const string ModuleName = "job_alerts.remoteok";
    private const int CloudflareWaitMs = 5000;

    public JobAlertProviderType ProviderType => JobAlertProviderType.RemoteOKApi;

    public async Task<IEnumerable<RawJobOffer>> FetchAsync(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogInformationEvent(ModuleName, "fetch_started", ("Url", url));

            var jsonContent = await FetchWithPlaywrightAsync(url);

            if (string.IsNullOrWhiteSpace(jsonContent))
            {
                logger.LogWarningEvent(ModuleName, "empty_response", ("Url", url));
                return [];
            }

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var apiResponse = JsonSerializer.Deserialize<List<RemoteOKJob>>(jsonContent, options);

            if (apiResponse == null || apiResponse.Count == 0)
            {
                logger.LogWarningEvent(ModuleName, "empty_jobs", ("Url", url));
                return [];
            }

            // First item is legal/metadata, skip it
            var jobs = apiResponse
                .Skip(1)
                .Where(j => !string.IsNullOrWhiteSpace(j.Position))
                .Select(ParseJob)
                .ToList();

            logger.LogInformationEvent(ModuleName, "fetch_completed",
                ("Url", url),
                ("JobCount", jobs.Count));

            return jobs;
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, ModuleName, "fetch_error", ("Url", url));
            return [];
        }
    }

    private async Task<string> FetchWithPlaywrightAsync(string url)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });

        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36"
        });

        var page = await context.NewPageAsync();

        try
        {
            await page.GotoAsync(url, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.NetworkIdle,
                Timeout = 30000
            });

            // Wait for Cloudflare challenge to complete
            await page.WaitForTimeoutAsync(CloudflareWaitMs);

            var content = await page.ContentAsync();

            // Check if we got blocked by Cloudflare
            if (content.Contains("Just a moment") || content.Contains("Checking your browser"))
            {
                logger.LogWarningEvent(ModuleName, "cloudflare_detected", ("Url", url));
                await page.WaitForTimeoutAsync(CloudflareWaitMs * 2);
                content = await page.ContentAsync();
            }

            return ExtractJsonContent(content);
        }
        finally
        {
            await page.CloseAsync();
            await context.CloseAsync();
        }
    }

    private static string ExtractJsonContent(string content)
    {
        // If it's already pure JSON array, return as is
        var trimmed = content.Trim();
        if (trimmed.StartsWith("["))
        {
            return trimmed;
        }

        // Try to extract JSON from pre tags (browsers wrap JSON in HTML)
        var preMatch = PreTagRegex().Match(content);
        if (preMatch.Success)
        {
            var jsonContent = System.Net.WebUtility.HtmlDecode(preMatch.Groups[1].Value);
            if (jsonContent.TrimStart().StartsWith("["))
            {
                return jsonContent;
            }
        }

        // Try to find JSON array in body
        var jsonMatch = JsonArrayRegex().Match(content);
        if (jsonMatch.Success)
        {
            return jsonMatch.Value;
        }

        return content;
    }

    [GeneratedRegex(@"<pre[^>]*>(.*?)</pre>", RegexOptions.Singleline)]
    private static partial Regex PreTagRegex();

    [GeneratedRegex(@"\[.*\]", RegexOptions.Singleline)]
    private static partial Regex JsonArrayRegex();

    private static RawJobOffer ParseJob(RemoteOKJob job)
    {
        var title = job.Position ?? "Untitled";
        var jobUrl = !string.IsNullOrWhiteSpace(job.Slug)
            ? $"https://remoteok.com/remote-jobs/{job.Slug}"
            : $"https://remoteok.com/remote-jobs/{job.Id}";

        var publishedAt = !string.IsNullOrWhiteSpace(job.Date)
            ? DateTime.TryParse(job.Date, out var dt) ? dt : DateTime.UtcNow
            : DateTime.UtcNow;

        var tags = job.Tags != null ? string.Join(", ", job.Tags) : null;
        var location = job.Location;

        // Build salary info if available
        string? salaryInfo = null;
        if (job.SalaryMin.HasValue || job.SalaryMax.HasValue)
        {
            var min = job.SalaryMin?.ToString("N0") ?? "?";
            var max = job.SalaryMax?.ToString("N0") ?? "?";
            salaryInfo = $"${min} - ${max}";
        }

        var fullContent = BuildFullContent(title, job.Company, location, tags, salaryInfo, job.Description);

        return new RawJobOffer(
            Title: title,
            Url: jobUrl,
            RawContent: fullContent,
            PublishedAt: publishedAt,
            Company: job.Company,
            Location: location,
            Category: null,
            Tags: tags);
    }

    private static string BuildFullContent(
        string title,
        string? company,
        string? location,
        string? tags,
        string? salary,
        string? description)
    {
        var parts = new List<string> { $"Title: {title}" };

        if (!string.IsNullOrWhiteSpace(company))
            parts.Add($"Company: {company}");

        if (!string.IsNullOrWhiteSpace(location))
            parts.Add($"Location: {location}");

        if (!string.IsNullOrWhiteSpace(tags))
            parts.Add($"Tags: {tags}");

        if (!string.IsNullOrWhiteSpace(salary))
            parts.Add($"Salary: {salary}");

        if (!string.IsNullOrWhiteSpace(description))
            parts.Add($"Description: {description}");

        return string.Join("\n", parts);
    }

    private class RemoteOKJob
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("slug")]
        public string? Slug { get; set; }

        [JsonPropertyName("company")]
        public string? Company { get; set; }

        [JsonPropertyName("position")]
        public string? Position { get; set; }

        [JsonPropertyName("tags")]
        public List<string>? Tags { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("location")]
        public string? Location { get; set; }

        [JsonPropertyName("date")]
        public string? Date { get; set; }

        [JsonPropertyName("salary_min")]
        public decimal? SalaryMin { get; set; }

        [JsonPropertyName("salary_max")]
        public decimal? SalaryMax { get; set; }
    }
}
