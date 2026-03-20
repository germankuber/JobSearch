using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.Logging;
using Microsoft.Playwright;

namespace JobSearch.BackgroundServices.JobAlerts.Providers;

public partial class Web3CareerScrapingProvider(
    IStructuredLogger<Web3CareerScrapingProvider> logger) : IScrapingJobFetchProvider
{
    private const string ModuleName = "job_alerts.web3career";
    private const int CloudflareWaitMs = 5000;
    private const int MaxPagesLimit = 50; // Safety limit to prevent infinite loops

    public JobAlertProviderType ProviderType => JobAlertProviderType.Web3CareerScraping;

    /// <summary>
    /// Simple fetch without pagination (for backwards compatibility and tests)
    /// </summary>
    public async Task<IEnumerable<RawJobOffer>> FetchAsync(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogInformationEvent(ModuleName, "fetch_started", ("Url", url));

            var htmlContent = await FetchPageWithPlaywrightAsync(url);

            if (string.IsNullOrWhiteSpace(htmlContent))
            {
                logger.LogWarningEvent(ModuleName, "empty_response", ("Url", url));
                return [];
            }

            var jobs = ExtractJobsFromJsonLd(htmlContent);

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

    /// <summary>
    /// Fetches jobs with pagination, stopping when jobs are older than maxJobAgeDays.
    /// </summary>
    public async Task<IEnumerable<RawJobOffer>> FetchWithPaginationAsync(
        string baseUrl,
        int maxJobAgeDays,
        CancellationToken cancellationToken = default)
    {
        var allJobs = new List<RawJobOffer>();
        var cutoffDate = DateTime.UtcNow.AddDays(-maxJobAgeDays);
        var currentPage = 1;

        logger.LogInformationEvent(ModuleName, "pagination_fetch_started",
            ("BaseUrl", baseUrl),
            ("MaxJobAgeDays", maxJobAgeDays),
            ("CutoffDate", cutoffDate.ToString("yyyy-MM-dd")));

        try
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

            try
            {
                while (currentPage <= MaxPagesLimit && !cancellationToken.IsCancellationRequested)
                {
                    var pageUrl = currentPage == 1
                        ? baseUrl
                        : $"{baseUrl}?page={currentPage}";

                    logger.LogDebugEvent(ModuleName, "fetching_page",
                        ("Page", currentPage),
                        ("Url", pageUrl));

                    var page = await context.NewPageAsync();
                    try
                    {
                        var htmlContent = await FetchPageContentAsync(page, pageUrl);

                        if (string.IsNullOrWhiteSpace(htmlContent))
                        {
                            logger.LogWarningEvent(ModuleName, "empty_page_response",
                                ("Page", currentPage));
                            break;
                        }

                        var pageJobs = ExtractJobsFromJsonLd(htmlContent);

                        if (pageJobs.Count == 0)
                        {
                            logger.LogInformationEvent(ModuleName, "no_jobs_on_page",
                                ("Page", currentPage));
                            break;
                        }

                        // Check if we found jobs older than cutoff
                        var oldestJobOnPage = pageJobs.MinBy(j => j.PublishedAt);
                        var newestJobOnPage = pageJobs.MaxBy(j => j.PublishedAt);

                        logger.LogDebugEvent(ModuleName, "page_jobs_info",
                            ("Page", currentPage),
                            ("JobCount", pageJobs.Count),
                            ("OldestJob", oldestJobOnPage?.PublishedAt?.ToString("yyyy-MM-dd") ?? "N/A"),
                            ("NewestJob", newestJobOnPage?.PublishedAt?.ToString("yyyy-MM-dd") ?? "N/A"));

                        // Add only jobs that are within the age limit
                        var validJobs = pageJobs.Where(j => j.PublishedAt == null || j.PublishedAt >= cutoffDate).ToList();
                        allJobs.AddRange(validJobs);

                        // If the oldest job on this page is older than cutoff, we're done
                        if (oldestJobOnPage?.PublishedAt < cutoffDate)
                        {
                            logger.LogInformationEvent(ModuleName, "reached_cutoff_date",
                                ("Page", currentPage),
                                ("OldestJobDate", oldestJobOnPage?.PublishedAt?.ToString("yyyy-MM-dd") ?? "N/A"),
                                ("CutoffDate", cutoffDate.ToString("yyyy-MM-dd")));
                            break;
                        }

                        currentPage++;
                    }
                    finally
                    {
                        await page.CloseAsync();
                    }

                    // Small delay between pages to be respectful
                    await Task.Delay(1000, cancellationToken);
                }
            }
            finally
            {
                await context.CloseAsync();
            }
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, ModuleName, "pagination_fetch_error",
                ("BaseUrl", baseUrl),
                ("CurrentPage", currentPage));
        }

        logger.LogInformationEvent(ModuleName, "pagination_fetch_completed",
            ("BaseUrl", baseUrl),
            ("TotalPages", currentPage),
            ("TotalJobs", allJobs.Count));

        return allJobs;
    }

    private async Task<string> FetchPageWithPlaywrightAsync(string url)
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
            return await FetchPageContentAsync(page, url);
        }
        finally
        {
            await page.CloseAsync();
            await context.CloseAsync();
        }
    }

    private async Task<string> FetchPageContentAsync(IPage page, string url)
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

        return content;
    }

    private List<RawJobOffer> ExtractJobsFromJsonLd(string html)
    {
        var jobs = new List<RawJobOffer>();

        // Find all JSON-LD script tags
        var matches = JsonLdRegex().Matches(html);

        foreach (Match match in matches)
        {
            try
            {
                var jsonContent = match.Groups[1].Value;
                var jsonLd = JsonSerializer.Deserialize<JsonLdJobPosting>(jsonContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (jsonLd == null || jsonLd.Type != "JobPosting")
                    continue;

                var job = ParseJobPosting(jsonLd);
                if (job != null)
                {
                    jobs.Add(job);
                }
            }
            catch (JsonException)
            {
                // Skip invalid JSON
                continue;
            }
        }

        return jobs;
    }

    private static RawJobOffer? ParseJobPosting(JsonLdJobPosting posting)
    {
        if (string.IsNullOrWhiteSpace(posting.Title))
            return null;

        var title = posting.Title;

        // Build URL - web3.career doesn't include URL in JSON-LD, so we create a search-friendly one
        var jobUrl = $"https://web3.career/remote-jobs";

        var publishedAt = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(posting.DatePosted))
        {
            if (DateTime.TryParse(posting.DatePosted, out var dt))
            {
                publishedAt = dt;
            }
        }

        var company = posting.HiringOrganization?.Name;
        var location = BuildLocation(posting);
        var salary = BuildSalary(posting.BaseSalary);

        var fullContent = BuildFullContent(
            title,
            company,
            location,
            posting.EmploymentType,
            salary,
            posting.Description);

        return new RawJobOffer(
            Title: title,
            Url: jobUrl,
            RawContent: fullContent,
            PublishedAt: publishedAt,
            Company: company,
            Location: location,
            Category: "Web3",
            Tags: null);
    }

    private static string? BuildLocation(JsonLdJobPosting posting)
    {
        if (posting.JobLocation?.Address == null)
            return posting.ApplicantLocationRequirements?.Name;

        var address = posting.JobLocation.Address;
        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(address.AddressLocality) && address.AddressLocality != "Anywhere")
            parts.Add(address.AddressLocality);

        if (!string.IsNullOrWhiteSpace(address.AddressCountry) && address.AddressCountry != "Anywhere")
            parts.Add(address.AddressCountry);

        return parts.Count > 0 ? string.Join(", ", parts) : posting.ApplicantLocationRequirements?.Name;
    }

    private static string? BuildSalary(JsonLdBaseSalary? baseSalary)
    {
        if (baseSalary?.Value == null)
            return null;

        var value = baseSalary.Value;
        var currency = baseSalary.Currency ?? "USD";

        if (value.MinValue.HasValue || value.MaxValue.HasValue)
        {
            var min = value.MinValue?.ToString("N0") ?? "?";
            var max = value.MaxValue?.ToString("N0") ?? "?";
            var unit = value.UnitText ?? "YEAR";
            return $"{currency} {min} - {max} / {unit}";
        }

        return null;
    }

    private static string BuildFullContent(
        string title,
        string? company,
        string? location,
        string? employmentType,
        string? salary,
        string? description)
    {
        var parts = new List<string> { $"Title: {title}" };

        if (!string.IsNullOrWhiteSpace(company))
            parts.Add($"Company: {company}");

        if (!string.IsNullOrWhiteSpace(location))
            parts.Add($"Location: {location}");

        if (!string.IsNullOrWhiteSpace(employmentType))
            parts.Add($"Type: {employmentType}");

        if (!string.IsNullOrWhiteSpace(salary))
            parts.Add($"Salary: {salary}");

        if (!string.IsNullOrWhiteSpace(description))
            parts.Add($"Description: {description}");

        return string.Join("\n", parts);
    }

    [GeneratedRegex(@"<script\s+type=""application/ld\+json""[^>]*>(.*?)</script>", RegexOptions.Singleline)]
    private static partial Regex JsonLdRegex();

    #region JSON-LD Models

    private class JsonLdJobPosting
    {
        [JsonPropertyName("@type")]
        public string? Type { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("datePosted")]
        public string? DatePosted { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("employmentType")]
        public string? EmploymentType { get; set; }

        [JsonPropertyName("baseSalary")]
        public JsonLdBaseSalary? BaseSalary { get; set; }

        [JsonPropertyName("hiringOrganization")]
        public JsonLdOrganization? HiringOrganization { get; set; }

        [JsonPropertyName("jobLocation")]
        public JsonLdJobLocation? JobLocation { get; set; }

        [JsonPropertyName("applicantLocationRequirements")]
        public JsonLdLocationRequirement? ApplicantLocationRequirements { get; set; }
    }

    private class JsonLdBaseSalary
    {
        [JsonPropertyName("currency")]
        public string? Currency { get; set; }

        [JsonPropertyName("value")]
        public JsonLdSalaryValue? Value { get; set; }
    }

    private class JsonLdSalaryValue
    {
        [JsonPropertyName("minValue")]
        public decimal? MinValue { get; set; }

        [JsonPropertyName("maxValue")]
        public decimal? MaxValue { get; set; }

        [JsonPropertyName("unitText")]
        public string? UnitText { get; set; }
    }

    private class JsonLdOrganization
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }

    private class JsonLdJobLocation
    {
        [JsonPropertyName("address")]
        public JsonLdAddress? Address { get; set; }
    }

    private class JsonLdAddress
    {
        [JsonPropertyName("addressCountry")]
        public string? AddressCountry { get; set; }

        [JsonPropertyName("addressLocality")]
        public string? AddressLocality { get; set; }

        [JsonPropertyName("addressRegion")]
        public string? AddressRegion { get; set; }
    }

    private class JsonLdLocationRequirement
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }

    #endregion
}
