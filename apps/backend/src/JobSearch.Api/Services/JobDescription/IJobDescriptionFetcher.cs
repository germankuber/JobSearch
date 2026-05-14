namespace JobSearch.Api.Services.JobDescription;

public interface IJobDescriptionFetcher
{
    Task<JobDescriptionResult> FetchAsync(Uri url, CancellationToken cancellationToken = default);
}

public record JobDescriptionResult(
    string Markdown,
    string? Title,
    string? SiteName,
    int RawHtmlLength);
