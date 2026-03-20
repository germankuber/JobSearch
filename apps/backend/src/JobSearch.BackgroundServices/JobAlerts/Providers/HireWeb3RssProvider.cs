using System.ServiceModel.Syndication;
using System.Xml;
using System.Xml.Linq;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.BackgroundServices.JobAlerts.Providers;

public class HireWeb3RssProvider(
    HttpClient httpClient,
    IStructuredLogger<HireWeb3RssProvider> logger) : IJobFetchProvider
{
    private const string ModuleName = "job_alerts.hireweb3";
    private static readonly XNamespace HireWeb3Ns = "http://hireweb3.io";

    public JobAlertProviderType ProviderType => JobAlertProviderType.HireWeb3Rss;

    public async Task<IEnumerable<RawJobOffer>> FetchAsync(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogInformationEvent(ModuleName, "fetch_started", ("Url", url));

            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; JobSearchBot/1.0)");

            var response = await httpClient.GetStringAsync(url, cancellationToken);

            var xmlSettings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Parse,
                XmlResolver = null
            };

            using var stringReader = new StringReader(response);
            using var xmlReader = XmlReader.Create(stringReader, xmlSettings);

            var feed = SyndicationFeed.Load(xmlReader);

            if (feed == null)
            {
                logger.LogWarningEvent(ModuleName, "empty_feed", ("Url", url));
                return [];
            }

            var jobs = feed.Items
                .Where(i => !string.IsNullOrWhiteSpace(i.Title?.Text))
                .Select(ParseFeedItem)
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

    private static RawJobOffer ParseFeedItem(SyndicationItem item)
    {
        var title = item.Title?.Text ?? "Untitled";
        var link = item.Links.FirstOrDefault()?.Uri?.ToString()
                   ?? item.Id
                   ?? string.Empty;
        var description = item.Summary?.Text ?? string.Empty;
        var publishedAt = item.PublishDate.UtcDateTime != DateTime.MinValue
            ? item.PublishDate.UtcDateTime
            : DateTime.UtcNow;

        // Extract custom HireWeb3 elements
        var companyName = GetExtensionValue(item, "companyName");
        var location = GetExtensionValue(item, "location");
        var locationType = GetExtensionValue(item, "locationType");
        var minSalary = GetExtensionValue(item, "minSalary");
        var maxSalary = GetExtensionValue(item, "maxSalary");

        // Build salary info if available
        string? salaryInfo = null;
        if (!string.IsNullOrWhiteSpace(minSalary) || !string.IsNullOrWhiteSpace(maxSalary))
        {
            var min = !string.IsNullOrWhiteSpace(minSalary) ? $"${minSalary}" : "?";
            var max = !string.IsNullOrWhiteSpace(maxSalary) ? $"${maxSalary}" : "?";
            salaryInfo = $"{min} - {max}";
        }

        var fullContent = BuildFullContent(
            title,
            companyName,
            location,
            locationType,
            salaryInfo,
            description);

        return new RawJobOffer(
            Title: title,
            Url: link,
            RawContent: fullContent,
            PublishedAt: publishedAt,
            Company: companyName,
            Location: location,
            Category: "Web3/Crypto",
            Tags: null);
    }

    private static string? GetExtensionValue(SyndicationItem item, string elementName)
    {
        var element = item.ElementExtensions
            .FirstOrDefault(e => e.OuterName == elementName &&
                                 e.OuterNamespace == HireWeb3Ns.NamespaceName);

        if (element == null)
            return null;

        try
        {
            using var reader = element.GetReader();
            return reader.ReadElementContentAsString();
        }
        catch
        {
            return null;
        }
    }

    private static string BuildFullContent(
        string title,
        string? company,
        string? location,
        string? locationType,
        string? salary,
        string? description)
    {
        var parts = new List<string> { $"Title: {title}" };

        if (!string.IsNullOrWhiteSpace(company))
            parts.Add($"Company: {company}");

        if (!string.IsNullOrWhiteSpace(location))
            parts.Add($"Location: {location}");

        if (!string.IsNullOrWhiteSpace(locationType))
            parts.Add($"Location Type: {locationType}");

        if (!string.IsNullOrWhiteSpace(salary))
            parts.Add($"Salary: {salary}");

        if (!string.IsNullOrWhiteSpace(description))
            parts.Add($"Description: {description}");

        return string.Join("\n", parts);
    }
}
