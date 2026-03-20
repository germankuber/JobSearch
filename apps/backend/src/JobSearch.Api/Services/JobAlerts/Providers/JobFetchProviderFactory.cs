using JobSearch.Data.Models;

namespace JobSearch.Api.Services.JobAlerts.Providers;

public class JobFetchProviderFactory : IJobFetchProviderFactory
{
    private readonly IEnumerable<IJobFetchProvider> _providers;
    private readonly ILogger<JobFetchProviderFactory> _logger;

    public JobFetchProviderFactory(
        IEnumerable<IJobFetchProvider> providers,
        ILogger<JobFetchProviderFactory> logger)
    {
        _providers = providers;
        _logger = logger;
    }

    public IJobFetchProvider GetProvider(JobAlertProviderType providerType)
    {
        var provider = _providers.FirstOrDefault(p => p.ProviderType == providerType);

        if (provider == null)
        {
            _logger.LogError("No provider found for provider type {ProviderType}", providerType);
            throw new InvalidOperationException($"No provider found for provider type '{providerType}'");
        }

        return provider;
    }
}
