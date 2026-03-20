using JobSearch.BackgroundServices.JobAlerts;
using JobSearch.BackgroundServices.JobAlerts.Providers;
using Microsoft.Extensions.DependencyInjection;

namespace JobSearch.BackgroundServices;

public static class DependencyInjection
{
    public static IServiceCollection AddBackgroundServices(this IServiceCollection services)
    {
        // Register job fetch providers
        services.AddHttpClient<RemoteYeahRssProvider>();
        services.AddScoped<IJobFetchProvider, RemoteYeahRssProvider>();
        services.AddScoped<IJobFetchProvider, CryptoJobsListRssProvider>();
        services.AddScoped<IJobFetchProviderFactory, JobFetchProviderFactory>();

        // Register background services
        services.AddHostedService<JobAlertBackgroundService>();

        return services;
    }
}
