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
}
