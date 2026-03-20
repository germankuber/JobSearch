using JobSearch.BackgroundServices.JobAlerts;
using JobSearch.BackgroundServices.JobAlerts.Providers;
using Microsoft.Extensions.DependencyInjection;

namespace JobSearch.BackgroundServices;

public static class DependencyInjection
{
    public static IServiceCollection AddBackgroundServices(this IServiceCollection services)
    {
        // Register job fetch providers
        // RemoteYeahRss and CryptoJobsListRss use Playwright (no HttpClient needed)
        services.AddHttpClient<WeWorkRemotelyRssProvider>();
        services.AddHttpClient<RemoteOKApiProvider>();
        services.AddScoped<IJobFetchProvider, RemoteYeahRssProvider>();
        services.AddScoped<IJobFetchProvider, CryptoJobsListRssProvider>();
        services.AddScoped<IJobFetchProvider, WeWorkRemotelyRssProvider>();
        services.AddScoped<IJobFetchProvider, RemoteOKApiProvider>();
        services.AddScoped<IJobFetchProviderFactory, JobFetchProviderFactory>();

        // Register background services
        services.AddHostedService<JobAlertBackgroundService>();

        return services;
    }
}
