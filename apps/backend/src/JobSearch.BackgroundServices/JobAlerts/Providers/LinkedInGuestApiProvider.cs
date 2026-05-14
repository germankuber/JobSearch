using System.Globalization;
using System.Web;
using HtmlAgilityPack;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.BackgroundServices.JobAlerts.Providers;

/// <summary>
/// Fetches LinkedIn job listings via the public guest API.
/// No login required. Uses per-alert configuration (custom URL or keywords/location).
/// </summary>
public class LinkedInGuestApiProvider(
    HttpClient httpClient,
    IStructuredLogger<LinkedInGuestApiProvider> logger) : IJobFetchProvider
{
    private const string ModuleName = "job_alerts.linkedin";

    private const string GuestSearchEndpoint =
        "https://www.linkedin.com/jobs-guest/jobs/api/seeMoreJobPostings/search";

    private const int MaxPages = 10;
    private const int PageSize = 10;
    private static readonly TimeSpan DelayBetweenPages = TimeSpan.FromSeconds(1);

    public JobAlertProviderType ProviderType => JobAlertProviderType.LinkedInGuestApi;

    public Task<IEnumerable<RawJobOffer>> FetchAsync(
        string url,
        CancellationToken cancellationToken = default)
    {
        // Without per-alert configuration this provider has nothing to query.
        logger.LogWarningEvent(ModuleName, "fetch_skipped_no_configuration");
        return Task.FromResult<IEnumerable<RawJobOffer>>([]);
    }

    public async Task<IEnumerable<RawJobOffer>> FetchAsync(
        string url,
        JobAlertConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var queryString = BuildQueryString(configuration);

        if (queryString is null)
        {
            logger.LogWarningEvent(ModuleName, "fetch_skipped_no_search_params",
                ("ConfigurationId", configuration.Id));
            return [];
        }

        logger.LogInformationEvent(ModuleName, "fetch_started",
            ("ConfigurationId", configuration.Id),
            ("Query", queryString));

        var allJobs = new List<RawJobOffer>();
        var seenUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var page = 0; page < MaxPages; page++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var pageUrl = $"{GuestSearchEndpoint}?{queryString}&start={page * PageSize}";

            try
            {
                var html = await GetHtmlAsync(pageUrl, cancellationToken);
                var pageJobs = ParseJobs(html).ToList();

                if (pageJobs.Count == 0)
                {
                    logger.LogInformationEvent(ModuleName, "page_empty_stopping",
                        ("Page", page),
                        ("TotalSoFar", allJobs.Count));
                    break;
                }

                var newOnThisPage = 0;
                foreach (var job in pageJobs)
                {
                    if (seenUrls.Add(job.Url))
                    {
                        allJobs.Add(job);
                        newOnThisPage++;
                    }
                }

                logger.LogInformationEvent(ModuleName, "page_fetched",
                    ("Page", page),
                    ("Found", pageJobs.Count),
                    ("New", newOnThisPage),
                    ("TotalSoFar", allJobs.Count));

                if (newOnThisPage == 0)
                {
                    break;
                }

                if (page < MaxPages - 1)
                {
                    await Task.Delay(DelayBetweenPages, cancellationToken);
                }
            }
            catch (HttpRequestException ex)
            {
                logger.LogErrorEvent(ex, ModuleName, "page_fetch_error",
                    ("Page", page),
                    ("StatusCode", (int?)ex.StatusCode ?? 0));
                break;
            }
        }

        logger.LogInformationEvent(ModuleName, "fetch_completed",
            ("ConfigurationId", configuration.Id),
            ("JobCount", allJobs.Count));

        return allJobs;
    }

    private async Task<string> GetHtmlAsync(string url, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd(
            "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 " +
            "(KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
        request.Headers.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
        request.Headers.AcceptLanguage.ParseAdd("en-US,en;q=0.9");

        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    private static IEnumerable<RawJobOffer> ParseJobs(string html)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        var cards = doc.DocumentNode.SelectNodes("//li") ?? new HtmlNodeCollection(null);

        foreach (var card in cards)
        {
            var titleNode = card.SelectSingleNode(".//h3[contains(@class, 'base-search-card__title')]");
            var companyNode = card.SelectSingleNode(".//h4[contains(@class, 'base-search-card__subtitle')]//a")
                ?? card.SelectSingleNode(".//h4[contains(@class, 'base-search-card__subtitle')]");
            var locationNode = card.SelectSingleNode(".//span[contains(@class, 'job-search-card__location')]");
            var linkNode = card.SelectSingleNode(".//a[contains(@class, 'base-card__full-link')]")
                ?? card.SelectSingleNode(".//a[contains(@class, 'base-card')]");
            var dateNode = card.SelectSingleNode(".//time");

            if (titleNode is null || linkNode is null)
            {
                continue;
            }

            var title = HtmlEntity.DeEntitize(titleNode.InnerText.Trim());
            var rawUrl = linkNode.GetAttributeValue("href", string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(rawUrl))
            {
                continue;
            }

            var canonicalUrl = StripTrackingParams(rawUrl);
            var company = companyNode is null
                ? null
                : HtmlEntity.DeEntitize(companyNode.InnerText.Trim());
            var location = locationNode is null
                ? null
                : HtmlEntity.DeEntitize(locationNode.InnerText.Trim());

            var publishedAt = ParseDate(dateNode);

            var rawContent = string.Join(" | ", new[]
            {
                $"Title: {title}",
                company is null ? null : $"Company: {company}",
                location is null ? null : $"Location: {location}"
            }.Where(s => s is not null));

            yield return new RawJobOffer(
                Title: title,
                Url: canonicalUrl,
                RawContent: rawContent,
                PublishedAt: publishedAt,
                Company: company,
                Location: location);
        }
    }

    private static string? BuildQueryString(JobAlertConfiguration configuration)
    {
        if (!string.IsNullOrWhiteSpace(configuration.LinkedInSearchUrl))
        {
            var parsed = TryExtractQuery(configuration.LinkedInSearchUrl);
            if (!string.IsNullOrWhiteSpace(parsed))
            {
                return parsed;
            }
        }

        var keywords = configuration.LinkedInKeywords?.Trim();
        var location = configuration.LinkedInLocation?.Trim();

        if (string.IsNullOrWhiteSpace(keywords) && string.IsNullOrWhiteSpace(location))
        {
            return null;
        }

        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(keywords))
        {
            parts.Add($"keywords={Uri.EscapeDataString(keywords)}");
        }
        if (!string.IsNullOrWhiteSpace(location))
        {
            parts.Add($"location={Uri.EscapeDataString(location)}");
        }
        return string.Join("&", parts);
    }

    private static string? TryExtractQuery(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return null;
        }

        var rawQuery = uri.Query.TrimStart('?');
        if (string.IsNullOrWhiteSpace(rawQuery))
        {
            return null;
        }

        // Forward every query parameter except those that don't apply to the
        // guest API (currentJobId is the active job in the navigator, not a filter).
        var collection = HttpUtility.ParseQueryString(rawQuery);
        var parts = new List<string>();
        foreach (string? key in collection)
        {
            if (string.IsNullOrEmpty(key))
            {
                continue;
            }

            if (string.Equals(key, "currentJobId", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(key, "start", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var value = collection[key];
            if (value is null)
            {
                continue;
            }

            parts.Add($"{Uri.EscapeDataString(key)}={Uri.EscapeDataString(value)}");
        }

        return parts.Count == 0 ? null : string.Join("&", parts);
    }

    private static string StripTrackingParams(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return url;
        }

        return $"{uri.Scheme}://{uri.Host}{uri.AbsolutePath}";
    }

    private static DateTime? ParseDate(HtmlNode? dateNode)
    {
        if (dateNode is null)
        {
            return null;
        }

        var datetime = dateNode.GetAttributeValue("datetime", string.Empty);
        if (DateTime.TryParse(datetime, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed))
        {
            return parsed.ToUniversalTime();
        }

        return null;
    }
}
