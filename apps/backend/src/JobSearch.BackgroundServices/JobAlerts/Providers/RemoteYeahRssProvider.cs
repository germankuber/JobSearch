using System.ServiceModel.Syndication;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.Logging;
using Microsoft.Playwright;

namespace JobSearch.BackgroundServices.JobAlerts.Providers;

public partial class RemoteYeahRssProvider(
    IStructuredLogger<RemoteYeahRssProvider> logger) : IJobFetchProvider
{
    private const string ModuleName = "job_alerts.remoteyeah";
    private const int CloudflareWaitMs = 5000;

    public JobAlertProviderType ProviderType => JobAlertProviderType.RemoteYeahRss;

    public async Task<IEnumerable<RawJobOffer>> FetchAsync(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogInformationEvent(ModuleName, "fetch_started",
                ("Url", url));

            var xmlContent = await FetchWithPlaywrightAsync(url);

            if (string.IsNullOrWhiteSpace(xmlContent))
            {
                logger.LogWarningEvent(ModuleName, "empty_response", ("Url", url));
                return [];
            }

            var sanitizedXml = SanitizeXml(xmlContent);

            using var stringReader = new StringReader(sanitizedXml);
            var xmlSettings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Parse,
                XmlResolver = null
            };
            using var xmlReader = XmlReader.Create(stringReader, xmlSettings);

            var feed = SyndicationFeed.Load(xmlReader);

            var jobs = feed.Items.Select(ParseJobItem).ToList();

            logger.LogInformationEvent(ModuleName, "fetch_completed",
                ("Url", url),
                ("JobCount", jobs.Count));

            return jobs;
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, ModuleName, "fetch_error",
                ("Url", url));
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

            // Get the page content (should be XML after Cloudflare passes)
            var content = await page.ContentAsync();

            // Check if we got XML or still HTML (Cloudflare page)
            if (content.Contains("<!DOCTYPE html>") && content.Contains("Just a moment"))
            {
                logger.LogWarningEvent(ModuleName, "cloudflare_blocked", ("Url", url));

                // Try waiting longer
                await page.WaitForTimeoutAsync(CloudflareWaitMs * 2);
                content = await page.ContentAsync();
            }

            // Extract XML from the page - it might be wrapped in HTML pre tags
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
