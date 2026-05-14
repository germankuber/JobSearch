using JobSearch.Data.Models;

namespace JobSearch.BackgroundServices.JobAlerts.Providers;

/// <summary>
/// Interface for job fetching providers. Each provider knows how to fetch jobs from a specific source.
/// </summary>
public interface IJobFetchProvider
{
    /// <summary>
    /// The type of provider this implementation handles.
    /// </summary>
    JobAlertProviderType ProviderType { get; }

    /// <summary>
    /// Fetches job offers from the provider.
    /// </summary>
    /// <param name="url">The URL to fetch from (RSS feed, API endpoint, etc.)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of raw job offers</returns>
    Task<IEnumerable<RawJobOffer>> FetchAsync(string url, CancellationToken cancellationToken = default);

    /// <summary>
    /// Fetches job offers using configuration-specific parameters (e.g. user-pasted
    /// LinkedIn URL or per-alert keywords). Default delegates to the URL-only overload
    /// so existing providers don't need changes.
    /// </summary>
    Task<IEnumerable<RawJobOffer>> FetchAsync(
        string url,
        JobAlertConfiguration configuration,
        CancellationToken cancellationToken = default)
        => FetchAsync(url, cancellationToken);
}

/// <summary>
/// Interface for scraping-based job fetching providers that support pagination.
/// These providers fetch multiple pages until jobs exceed the maximum age.
/// </summary>
public interface IScrapingJobFetchProvider : IJobFetchProvider
{
    /// <summary>
    /// Fetches job offers with pagination, stopping when jobs are older than maxJobAgeDays.
    /// </summary>
    /// <param name="baseUrl">The base URL to fetch from</param>
    /// <param name="maxJobAgeDays">Stop fetching when jobs are older than this many days</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of raw job offers from all pages</returns>
    Task<IEnumerable<RawJobOffer>> FetchWithPaginationAsync(
        string baseUrl,
        int maxJobAgeDays,
        CancellationToken cancellationToken = default);
}
