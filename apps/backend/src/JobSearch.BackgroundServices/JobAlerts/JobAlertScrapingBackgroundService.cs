using System.Security.Cryptography;
using System.Text;
using Hangfire;
using JobSearch.BackgroundServices.JobAlerts.Providers;
using JobSearch.Data;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.JobOfferProcessing;
using JobSearch.Infrastructure.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace JobSearch.BackgroundServices.JobAlerts;

/// <summary>
/// Background service for scraping-based job alert providers.
/// Runs on a separate, longer interval than RSS/API providers because
/// scraping providers typically fetch all pages and are more resource-intensive.
/// </summary>
public class JobAlertScrapingBackgroundService(
    IServiceProvider serviceProvider,
    IOptions<JobAlertsSettings> settings,
    IStructuredLogger<JobAlertScrapingBackgroundService> logger) : BackgroundService
{
    private const string ModuleName = "job_alerts.scraping";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var pollingInterval = TimeSpan.FromHours(settings.Value.ScrapingPollingIntervalHours);

        logger.LogInformationEvent(ModuleName, "service_started",
            ("PollingIntervalHours", settings.Value.ScrapingPollingIntervalHours));

        // Run immediately on startup
        try
        {
            await ProcessScrapingProvidersAsync(stoppingToken);
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, ModuleName, "startup_processing_error");
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(pollingInterval, stoppingToken);

            try
            {
                await ProcessScrapingProvidersAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogErrorEvent(ex, ModuleName, "processing_error");
            }
        }

        logger.LogInformationEvent(ModuleName, "service_stopped");
    }

    private async Task ProcessScrapingProvidersAsync(CancellationToken cancellationToken)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var providerFactory = scope.ServiceProvider.GetRequiredService<IJobFetchProviderFactory>();

        // Only get configurations that have scraping providers
        var activeConfigurations = await dbContext.JobAlertConfigurations
            .Where(c => c.IsActive)
            .Include(c => c.ConfigurationProviders)
                .ThenInclude(cp => cp.JobAlertProvider)
            .Where(c => c.ConfigurationProviders.Any(cp => cp.JobAlertProvider.FetchType == JobAlertFetchType.Scraping))
            .ToListAsync(cancellationToken);

        if (activeConfigurations.Count == 0)
        {
            logger.LogDebugEvent(ModuleName, "no_active_configurations");
            return;
        }

        logger.LogInformationEvent(ModuleName, "processing_configurations",
            ("ConfigurationCount", activeConfigurations.Count));

        // Only fetch from scraping providers
        var scrapingProviders = activeConfigurations
            .SelectMany(c => c.ConfigurationProviders)
            .Select(cp => cp.JobAlertProvider)
            .Where(p => p.FetchType == JobAlertFetchType.Scraping)
            .DistinctBy(p => p.Id)
            .ToList();

        logger.LogInformationEvent(ModuleName, "fetching_scraping_providers",
            ("ProviderCount", scrapingProviders.Count));

        var fetchedJobsByProvider = new Dictionary<Guid, List<RawJobOffer>>();

        var maxJobAgeDays = settings.Value.ScrapingMaxJobAgeDays;

        foreach (var provider in scrapingProviders)
        {
            try
            {
                var fetcher = providerFactory.GetProvider(provider.Name);

                // Use pagination method if provider supports it
                IEnumerable<RawJobOffer> jobs;
                if (fetcher is IScrapingJobFetchProvider scrapingFetcher)
                {
                    jobs = await scrapingFetcher.FetchWithPaginationAsync(
                        provider.Url,
                        maxJobAgeDays,
                        cancellationToken);
                }
                else
                {
                    jobs = await fetcher.FetchAsync(provider.Url, cancellationToken);
                }

                fetchedJobsByProvider[provider.Id] = [..jobs];

                logger.LogInformationEvent(ModuleName, "provider_fetch_completed",
                    ("ProviderId", provider.Id),
                    ("ProviderName", provider.Name.ToString()),
                    ("JobCount", fetchedJobsByProvider[provider.Id].Count));
            }
            catch (Exception ex)
            {
                logger.LogErrorEvent(ex, ModuleName, "provider_fetch_error",
                    ("ProviderId", provider.Id),
                    ("ProviderName", provider.Name.ToString()));
                fetchedJobsByProvider[provider.Id] = [];
            }
        }

        var newJobOfferIds = new List<Guid>();

        foreach (var config in activeConfigurations)
        {
            var addedIds = await ProcessConfigurationJobsAsync(
                dbContext,
                config,
                fetchedJobsByProvider,
                cancellationToken);

            newJobOfferIds.AddRange(addedIds);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        // Enqueue new jobs for AI processing
        var client = new BackgroundJobClient();
        foreach (var jobOfferId in newJobOfferIds)
        {
            client.Create<IJobOfferProcessor>(
                processor => processor.ProcessAsync(jobOfferId, CancellationToken.None),
                new Hangfire.States.EnqueuedState(HangfireQueues.JobOfferProcessing));
        }

        if (newJobOfferIds.Count > 0)
        {
            logger.LogInformationEvent(ModuleName, "jobs_enqueued_for_processing",
                ("JobCount", newJobOfferIds.Count));
        }
    }

    private async Task<List<Guid>> ProcessConfigurationJobsAsync(
        ApplicationDbContext dbContext,
        JobAlertConfiguration config,
        Dictionary<Guid, List<RawJobOffer>> fetchedJobsByProvider,
        CancellationToken cancellationToken)
    {
        // Only process scraping providers for this configuration
        var scrapingProviderIds = config.ConfigurationProviders
            .Where(cp => cp.JobAlertProvider.FetchType == JobAlertFetchType.Scraping)
            .Select(cp => cp.JobAlertProviderId)
            .ToList();

        var addedJobIds = new List<Guid>();

        foreach (var providerId in scrapingProviderIds)
        {
            if (!fetchedJobsByProvider.TryGetValue(providerId, out var jobs))
            {
                continue;
            }

            var provider = config.ConfigurationProviders
                .First(cp => cp.JobAlertProviderId == providerId)
                .JobAlertProvider;

            foreach (var job in jobs)
            {
                if (string.IsNullOrWhiteSpace(job.Url))
                {
                    continue;
                }

                var urlHash = ComputeUrlHash(job.Url);

                var exists = await dbContext.JobOffers
                    .AnyAsync(j => j.JobAlertConfigurationId == config.Id && j.UrlHash == urlHash, cancellationToken);

                if (exists)
                {
                    continue;
                }

                var jobOfferId = Guid.NewGuid();
                var jobOffer = new JobOffer
                {
                    Id = jobOfferId,
                    Title = job.Title,
                    Url = job.Url,
                    UrlHash = urlHash,
                    RawContent = job.RawContent,
                    Source = provider.Name.ToString(),
                    Status = JobOfferStatus.Pending,
                    ScorePercentage = null,
                    AiReasoning = null,
                    FetchedAt = DateTime.UtcNow,
                    ProcessedAt = null,
                    JobAlertConfigurationId = config.Id,
                    JobAlertProviderId = providerId
                };

                dbContext.JobOffers.Add(jobOffer);
                addedJobIds.Add(jobOfferId);
            }
        }

        if (addedJobIds.Count > 0)
        {
            logger.LogInformationEvent(ModuleName, "jobs_added_to_configuration",
                ("ConfigurationId", config.Id),
                ("ConfigurationName", config.Name),
                ("JobsAdded", addedJobIds.Count));
        }

        return addedJobIds;
    }

    private static string ComputeUrlHash(string url)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(url.ToLowerInvariant()));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
