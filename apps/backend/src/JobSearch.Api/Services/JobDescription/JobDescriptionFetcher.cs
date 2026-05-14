using System.Text.RegularExpressions;
using JobSearch.Api.Interfaces;
using ReverseMarkdown;
using SmartReader;

namespace JobSearch.Api.Services.JobDescription;

public class JobDescriptionFetcher(
    IHttpClientFactory httpClientFactory,
    IStructuredLogger<JobDescriptionFetcher> logger) : IJobDescriptionFetcher
{
    private const string HttpClientName = "JobDescriptionFetcher";
    private const string ModuleName = "JobDescriptionFetcher";
    private const string UserAgent =
        "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 " +
        "(KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36";
    private const int MinUsefulMarkdownChars = 200;

    private static readonly Regex DataImageRegex = new(
        @"!\[[^\]]*\]\(\s*data:[^)]+\)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex HttpImageRegex = new(
        @"!\[[^\]]*\]\(\s*https?:[^)]+\)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex MultipleBlankLinesRegex = new(
        @"\n{3,}",
        RegexOptions.Compiled);

    public async Task<JobDescriptionResult> FetchAsync(Uri url, CancellationToken cancellationToken = default)
    {
        logger.LogInformationEvent(ModuleName, "Fetch_Started", ("Url", url.ToString()));

        var html = await DownloadHtmlAsync(url, cancellationToken);

        var article = await ParseArticleAsync(url, html, cancellationToken);

        var contentHtml = !string.IsNullOrWhiteSpace(article?.Content)
            ? article!.Content
            : html;

        var converter = new Converter(new Config
        {
            UnknownTags = Config.UnknownTagsOption.Bypass,
            GithubFlavored = true,
            RemoveComments = true,
            SmartHrefHandling = true
        });

        var markdown = converter.Convert(contentHtml).Trim();

        var lengthBefore = markdown.Length;
        markdown = StripImages(markdown);
        var lengthAfter = markdown.Length;
        var imageCharsRemoved = lengthBefore - lengthAfter;

        if (imageCharsRemoved > 0)
        {
            logger.LogInformationEvent(ModuleName, "Fetch_ImagesStripped",
                ("Url", url.ToString()),
                ("CharsRemoved", imageCharsRemoved));
        }

        if (markdown.Length < MinUsefulMarkdownChars)
        {
            logger.LogWarningEvent(ModuleName, "Fetch_LowContent",
                ("Url", url.ToString()),
                ("MarkdownChars", markdown.Length),
                ("HtmlChars", html.Length));
        }
        else
        {
            logger.LogInformationEvent(ModuleName, "Fetch_Completed",
                ("Url", url.ToString()),
                ("Title", article?.Title ?? string.Empty),
                ("MarkdownChars", markdown.Length),
                ("HtmlChars", html.Length));
        }

        return new JobDescriptionResult(
            Markdown: markdown,
            Title: article?.Title,
            SiteName: article?.SiteName,
            RawHtmlLength: html.Length);
    }

    private static string StripImages(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
            return markdown;

        var withoutDataImages = DataImageRegex.Replace(markdown, string.Empty);
        var withoutHttpImages = HttpImageRegex.Replace(withoutDataImages, string.Empty);
        var collapsed = MultipleBlankLinesRegex.Replace(withoutHttpImages, "\n\n");
        return collapsed.Trim();
    }

    private async Task<string> DownloadHtmlAsync(Uri url, CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient(HttpClientName);
        client.Timeout = TimeSpan.FromSeconds(30);

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd(UserAgent);
        request.Headers.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
        request.Headers.AcceptLanguage.ParseAdd("en-US,en;q=0.9,es;q=0.8");

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, ModuleName, "Fetch_HttpFailed", ("Url", url.ToString()));
            throw new InvalidOperationException(
                $"Failed to fetch URL '{url}'. Is the host reachable?", ex);
        }

        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarningEvent(ModuleName, "Fetch_NonSuccess",
                ("Url", url.ToString()),
                ("Status", (int)response.StatusCode));
            throw new InvalidOperationException(
                $"URL '{url}' returned HTTP {(int)response.StatusCode}.");
        }

        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    private async Task<Article?> ParseArticleAsync(Uri url, string html, CancellationToken cancellationToken)
    {
        try
        {
            var reader = new Reader(url.ToString(), html);
            return await reader.GetArticleAsync().WaitAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent(ModuleName, "Readability_Failed",
                ("Url", url.ToString()),
                ("Error", ex.Message));
            return null;
        }
    }
}
