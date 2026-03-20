using System.ServiceModel.Syndication;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.Logging;
using Microsoft.Playwright;

namespace JobSearch.BackgroundServices.JobAlerts.Providers;

public partial class WeWorkRemotelyRssProvider(
    IStructuredLogger<WeWorkRemotelyRssProvider> logger) : IJobFetchProvider
{
    private const string ModuleName = "job_alerts.weworkremotely";
    private const int CloudflareWaitMs = 5000;

    public JobAlertProviderType ProviderType => JobAlertProviderType.WeWorkRemotelyRss;

    public async Task<IEnumerable<RawJobOffer>> FetchAsync(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogInformationEvent(ModuleName, "fetch_started", ("Url", url));

            var xmlContent = await FetchWithPlaywrightAsync(url);

            if (string.IsNullOrWhiteSpace(xmlContent))
            {
                logger.LogWarningEvent(ModuleName, "empty_response", ("Url", url));
                return [];
            }

            var sanitizedXml = SanitizeXml(xmlContent);

            using var stringReader = new StringReader(sanitizedXml);
            using var xmlReader = XmlReader.Create(stringReader);

            var feed = SyndicationFeed.Load(xmlReader);
            var jobs = feed.Items.Select(ParseJobItem).ToList();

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

            return ExtractXmlContent(content);
        }
        finally
        {
            await page.CloseAsync();
            await context.CloseAsync();
        }
    }

    private static string ExtractXmlContent(string content)
    {
        // If it's already pure XML, return as is
        if (content.TrimStart().StartsWith("<?xml") || content.TrimStart().StartsWith("<rss"))
        {
            return content;
        }

        // Try to extract XML from pre tags (browsers sometimes wrap XML in HTML)
        var preMatch = PreTagRegex().Match(content);
        if (preMatch.Success)
        {
            var xmlContent = System.Net.WebUtility.HtmlDecode(preMatch.Groups[1].Value);
            if (xmlContent.Contains("<rss") || xmlContent.Contains("<?xml"))
            {
                return xmlContent;
            }
        }

        // Try to find RSS content in the body
        var rssMatch = RssContentRegex().Match(content);
        if (rssMatch.Success)
        {
            return rssMatch.Groups[1].Value;
        }

        return content;
    }

    [GeneratedRegex(@"<pre[^>]*>(.*?)</pre>", RegexOptions.Singleline)]
    private static partial Regex PreTagRegex();

    [GeneratedRegex(@"(<\?xml.*?</rss>)", RegexOptions.Singleline)]
    private static partial Regex RssContentRegex();

    [GeneratedRegex(@"&(?!(amp|lt|gt|apos|quot|#\d+|#x[\da-fA-F]+);)")]
    private static partial Regex UnescapedAmpersandRegex();

    private static string SanitizeXml(string xml) =>
        UnescapedAmpersandRegex().Replace(xml, "&amp;");

    private static RawJobOffer ParseJobItem(SyndicationItem item)
    {
        var rawTitle = item.Title?.Text ?? "Untitled";
        var url = item.Links.FirstOrDefault()?.Uri?.ToString() ?? "";
        var publishedAt = item.PublishDate.UtcDateTime;

        // WeWorkRemotely title format: "Company: Job Title"
        var (company, jobTitle) = ParseTitle(rawTitle);

        // Custom elements
        var region = GetExtensionValue(item, "region");
        var country = GetExtensionValue(item, "country");
        var jobType = GetExtensionValue(item, "type");
        var category = GetExtensionValue(item, "category");
        var skills = GetExtensionValue(item, "skills");

        // Build location from region + country
        var location = BuildLocation(region, country);

        var rawContent = GetItemContent(item);
        var fullContent = BuildFullContent(jobTitle, company, location, category, jobType, skills, rawContent);

        return new RawJobOffer(
            Title: jobTitle,
            Url: url,
            RawContent: fullContent,
            PublishedAt: publishedAt,
            Company: company,
            Location: location,
            Category: category,
            Tags: skills);
    }

    private static (string? company, string title) ParseTitle(string rawTitle)
    {
        // Format: "Company: Job Title"
        var colonIndex = rawTitle.IndexOf(':');
        if (colonIndex > 0 && colonIndex < rawTitle.Length - 1)
        {
            var company = rawTitle[..colonIndex].Trim();
            var title = rawTitle[(colonIndex + 1)..].Trim();
            return (company, title);
        }
        return (null, rawTitle);
    }

    private static string? BuildLocation(string? region, string? country)
    {
        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(region))
            parts.Add(region);

        if (!string.IsNullOrWhiteSpace(country))
            parts.Add(country);

        return parts.Count > 0 ? string.Join(" - ", parts) : null;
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
                var value = xElement?.Value;
                return string.IsNullOrWhiteSpace(value) ? null : value;
            }
            catch
            {
                try
                {
                    var value = extension.GetObject<string>();
                    return string.IsNullOrWhiteSpace(value) ? null : value;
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
        // First try the description element
        if (item.Summary != null && !string.IsNullOrWhiteSpace(item.Summary.Text))
        {
            return item.Summary.Text;
        }

        if (item.Content is TextSyndicationContent textContent)
        {
            return textContent.Text;
        }

        // Try content:encoded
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

        // Try description extension
        var description = GetExtensionValue(item, "description");
        if (!string.IsNullOrWhiteSpace(description))
        {
            return description;
        }

        return null;
    }

    private static string BuildFullContent(
        string title,
        string? company,
        string? location,
        string? category,
        string? jobType,
        string? skills,
        string? rawContent)
    {
        var parts = new List<string> { $"Title: {title}" };

        if (!string.IsNullOrWhiteSpace(company))
            parts.Add($"Company: {company}");

        if (!string.IsNullOrWhiteSpace(location))
            parts.Add($"Location: {location}");

        if (!string.IsNullOrWhiteSpace(category))
            parts.Add($"Category: {category}");

        if (!string.IsNullOrWhiteSpace(jobType))
            parts.Add($"Type: {jobType}");

        if (!string.IsNullOrWhiteSpace(skills))
            parts.Add($"Skills: {skills}");

        if (!string.IsNullOrWhiteSpace(rawContent))
            parts.Add($"Description: {rawContent}");

        return string.Join("\n", parts);
    }
}
