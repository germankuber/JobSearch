using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.Logging;
using Microsoft.Playwright;

namespace JobSearch.BackgroundServices.JobAlerts.Providers;

public partial class RemotiveApiProvider(
    IStructuredLogger<RemotiveApiProvider> logger) : IJobFetchProvider
{
    private const string ModuleName = "job_alerts.remotive";
    private const int CloudflareWaitMs = 5000;

    public JobAlertProviderType ProviderType => JobAlertProviderType.RemotiveApi;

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

            var apiResponse = JsonSerializer.Deserialize<RemotiveResponse>(jsonContent, options);

            if (apiResponse?.Jobs == null || apiResponse.Jobs.Count == 0)
            {
                logger.LogWarningEvent(ModuleName, "empty_jobs", ("Url", url));
                return [];
            }

            var jobs = apiResponse.Jobs
                .Where(j => !string.IsNullOrWhiteSpace(j.Title))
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

            // Get the page content
            var content = await page.ContentAsync();

            // Check if we got blocked by Cloudflare
            if (content.Contains("Just a moment") || content.Contains("Checking your browser"))
            {
                logger.LogWarningEvent(ModuleName, "cloudflare_detected", ("Url", url));

                // Try waiting longer
                await page.WaitForTimeoutAsync(CloudflareWaitMs * 2);
                content = await page.ContentAsync();
            }

            // Extract JSON from the page content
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
        // If it's already pure JSON, return as is
        var trimmed = content.Trim();
        if (trimmed.StartsWith("{") || trimmed.StartsWith("["))
        {
            return trimmed;
        }

        // Try to extract JSON from pre tags (browsers wrap JSON in HTML)
        var preMatch = PreTagRegex().Match(content);
        if (preMatch.Success)
        {
            var jsonContent = System.Net.WebUtility.HtmlDecode(preMatch.Groups[1].Value);
            if (jsonContent.TrimStart().StartsWith("{") || jsonContent.TrimStart().StartsWith("["))
            {
                return jsonContent;
            }
        }

        // Try to find JSON object in body
        var jsonMatch = JsonObjectRegex().Match(content);
        if (jsonMatch.Success)
        {
            return jsonMatch.Value;
        }

        return content;
    }

    [GeneratedRegex(@"<pre[^>]*>(.*?)</pre>", RegexOptions.Singleline)]
    private static partial Regex PreTagRegex();

    [GeneratedRegex(@"\{[^{}]*""jobs""\s*:\s*\[.*?\]\s*\}", RegexOptions.Singleline)]
    private static partial Regex JsonObjectRegex();

    private static RawJobOffer ParseJob(RemotiveJob job)
    {
        var title = job.Title ?? "Untitled";
        var jobUrl = job.Url ?? $"https://remotive.com/remote-jobs/{job.Id}";

        var publishedAt = !string.IsNullOrWhiteSpace(job.PublicationDate)
            ? DateTime.TryParse(job.PublicationDate, out var dt) ? dt : DateTime.UtcNow
            : DateTime.UtcNow;

        var tags = job.Tags != null ? string.Join(", ", job.Tags) : null;

        var fullContent = BuildFullContent(
            title,
            job.CompanyName,
            job.CandidateRequiredLocation,
            job.Category,
            tags,
            job.Salary,
            job.JobType,
            job.Description);

        return new RawJobOffer(
            Title: title,
            Url: jobUrl,
            RawContent: fullContent,
            PublishedAt: publishedAt,
            Company: job.CompanyName,
            Location: job.CandidateRequiredLocation,
            Category: job.Category,
            Tags: tags);
    }

    private static string BuildFullContent(
        string title,
        string? company,
        string? location,
        string? category,
        string? tags,
        string? salary,
        string? jobType,
        string? description)
    {
        var parts = new List<string> { $"Title: {title}" };

        if (!string.IsNullOrWhiteSpace(company))
            parts.Add($"Company: {company}");

        if (!string.IsNullOrWhiteSpace(location))
            parts.Add($"Location: {location}");

        if (!string.IsNullOrWhiteSpace(category))
            parts.Add($"Category: {category}");

        if (!string.IsNullOrWhiteSpace(tags))
            parts.Add($"Tags: {tags}");

        if (!string.IsNullOrWhiteSpace(salary))
            parts.Add($"Salary: {salary}");

        if (!string.IsNullOrWhiteSpace(jobType))
            parts.Add($"Job Type: {jobType}");

        if (!string.IsNullOrWhiteSpace(description))
            parts.Add($"Description: {description}");

        return string.Join("\n", parts);
    }

    private class RemotiveResponse
    {
        [JsonPropertyName("job-count")]
        public int JobCount { get; set; }

        [JsonPropertyName("jobs")]
        public List<RemotiveJob> Jobs { get; set; } = [];
    }

    private class RemotiveJob
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("url")]
        public string? Url { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("company_name")]
        public string? CompanyName { get; set; }

        [JsonPropertyName("company_logo")]
        public string? CompanyLogo { get; set; }

        [JsonPropertyName("category")]
        public string? Category { get; set; }

        [JsonPropertyName("tags")]
        public List<string>? Tags { get; set; }

        [JsonPropertyName("job_type")]
        public string? JobType { get; set; }

        [JsonPropertyName("publication_date")]
        public string? PublicationDate { get; set; }

        [JsonPropertyName("candidate_required_location")]
        public string? CandidateRequiredLocation { get; set; }

        [JsonPropertyName("salary")]
        public string? Salary { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }
    }
}
