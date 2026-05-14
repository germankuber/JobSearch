using JobSearch.BackgroundServices.JobAlerts;
using JobSearch.BackgroundServices.JobAlerts.Providers;
using Microsoft.Extensions.DependencyInjection;

namespace JobSearch.BackgroundServices;

public static class DependencyInjection
{
    public static IServiceCollection AddBackgroundServices(this IServiceCollection services)
    {
        // Register job fetch providers
        // Playwright-based providers (Cloudflare bypass): RemoteYeahRss, CryptoJobsListRss, WeWorkRemotelyRss, RemoteOKApi, RemotiveApi
        // HttpClient-based providers: HireWeb3Rss (Vercel, no Cloudflare)
        services.AddHttpClient<HireWeb3RssProvider>();
        services.AddHttpClient<LinkedInGuestApiProvider>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });
        services.AddScoped<IJobFetchProvider, RemoteYeahRssProvider>();
        services.AddScoped<IJobFetchProvider, CryptoJobsListRssProvider>();
        services.AddScoped<IJobFetchProvider, WeWorkRemotelyRssProvider>();
        services.AddScoped<IJobFetchProvider, RemoteOKApiProvider>();
        services.AddScoped<IJobFetchProvider, RemotiveApiProvider>();
        services.AddScoped<IJobFetchProvider, HireWeb3RssProvider>();
        services.AddScoped<IJobFetchProvider, Web3CareerScrapingProvider>();
        services.AddScoped<IJobFetchProvider>(sp => sp.GetRequiredService<LinkedInGuestApiProvider>());
        services.AddScoped<IJobFetchProviderFactory, JobFetchProviderFactory>();

        // Shared executor used by background services and the on-demand "Run" endpoint
        services.AddSingleton<IJobAlertExecutor, JobAlertExecutor>();

        // Register background services
        // RSS/API providers run frequently (every N minutes)
        // services.AddHostedService<JobAlertBackgroundService>();
        // Scraping providers run less frequently (every N hours) with pagination
        // services.AddHostedService<JobAlertScrapingBackgroundService>();

        return services;
    }
}
