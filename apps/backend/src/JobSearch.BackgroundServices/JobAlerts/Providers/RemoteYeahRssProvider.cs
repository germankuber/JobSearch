using System.ServiceModel.Syndication;
using System.Xml;
using System.Xml.Linq;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.BackgroundServices.JobAlerts.Providers;

public class RemoteYeahRssProvider : IJobFetchProvider
{
    private const string ModuleName = "job_alerts.remoteyeah";

    private readonly HttpClient _httpClient;
    private readonly IStructuredLogger<RemoteYeahRssProvider> _logger;

    public RemoteYeahRssProvider(HttpClient httpClient, IStructuredLogger<RemoteYeahRssProvider> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public JobAlertProviderType ProviderType => JobAlertProviderType.RemoteYeahRss;

    public async Task<IEnumerable<RawJobOffer>> FetchAsync(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformationEvent(ModuleName, "fetch_started",
                ("Url", url));

            var response = await _httpClient.GetStringAsync(url, cancellationToken);

            using var stringReader = new StringReader(response);
            using var xmlReader = XmlReader.Create(stringReader);

            var feed = SyndicationFeed.Load(xmlReader);

            var jobs = feed.Items.Select(item => ParseJobItem(item)).ToList();

            _logger.LogInformationEvent(ModuleName, "fetch_completed",
                ("Url", url),
                ("JobCount", jobs.Count));

            return jobs;
        }
        catch (Exception ex)
        {
            _logger.LogErrorEvent(ex, ModuleName, "fetch_error",
                ("Url", url));
            return [];
        }
    }

    private RawJobOffer ParseJobItem(SyndicationItem item)
    {
        var title = item.Title?.Text ?? "Untitled";
        var url = item.Links.FirstOrDefault()?.Uri?.ToString() ?? "";
        var publishedAt = item.PublishDate.UtcDateTime;

        var company = GetExtensionValue(item, "company");
        var location = GetExtensionValue(item, "location");
        var category = GetExtensionValue(item, "category");
        var tags = GetExtensionValue(item, "tags");

        var rawContent = GetItemContent(item);
        var fullContent = BuildFullContent(title, company, location, category, tags, rawContent);

        return new RawJobOffer(
            Title: title,
            Url: url,
            RawContent: fullContent,
            PublishedAt: publishedAt,
            Company: company,
            Location: location,
            Category: category,
            Tags: tags);
    }

    private static string? GetExtensionValue(SyndicationItem item, string elementName)
    {
        var extension = item.ElementExtensions
            .FirstOrDefault(e => e.OuterName.Equals(elementName, StringComparison.OrdinalIgnoreCase));

        if (extension != null)
        {
            try
            {
                var xElement = extension.GetObject<XElement>();
                return xElement?.Value;
            }
            catch
            {
                try
                {
                    return extension.GetObject<string>();
                }
                catch
                {
                    return null;
                }
            }
        }

        return null;
    }

    private static string? GetItemContent(SyndicationItem item)
    {
        if (item.Content is TextSyndicationContent textContent)
        {
            return textContent.Text;
        }

        if (item.Summary != null)
        {
            return item.Summary.Text;
        }

        var contentEncoded = item.ElementExtensions
            .FirstOrDefault(e => e.OuterName == "encoded" && e.OuterNamespace == "http://purl.org/rss/1.0/modules/content/");

        if (contentEncoded != null)
        {
            try
            {
                var xElement = contentEncoded.GetObject<XElement>();
                return xElement?.Value;
            }
            catch
            {
                return null;
            }
        }

        return null;
    }

    private static string BuildFullContent(
        string title,
        string? company,
        string? location,
        string? category,
        string? tags,
        string? rawContent)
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

        if (!string.IsNullOrWhiteSpace(rawContent))
            parts.Add($"Description: {rawContent}");

        return string.Join("\n", parts);
    }
}
