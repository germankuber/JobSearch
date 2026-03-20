using JobSearch.Data.Models;

namespace JobSearch.BackgroundServices.JobAlerts.Providers;

/// <summary>
/// Factory for creating job fetch providers based on the provider type.
/// </summary>
public interface IJobFetchProviderFactory
{
    /// <summary>
    /// Gets the appropriate provider for the given provider type.
    /// </summary>
    /// <param name="providerType">The provider type (e.g., RemoteYeahRss)</param>
    /// <returns>The provider implementation</returns>
    IJobFetchProvider GetProvider(JobAlertProviderType providerType);
}
