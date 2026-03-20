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

public class JobAlertBackgroundService(
    IServiceProvider serviceProvider,
    IOptions<JobAlertsSettings> settings,
    IStructuredLogger<JobAlertBackgroundService> logger) : BackgroundService
{
    private const string ModuleName = "job_alerts";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var pollingInterval = TimeSpan.FromMinutes(settings.Value.PollingIntervalMinutes);

        logger.LogInformationEvent(ModuleName, "service_started",
            ("PollingIntervalMinutes", settings.Value.PollingIntervalMinutes));

        // Run immediately on startup
        try
        {
            await ProcessJobAlertsAsync(stoppingToken);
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
                await ProcessJobAlertsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogErrorEvent(ex, ModuleName, "processing_error");
            }
        }

        logger.LogInformationEvent(ModuleName, "service_stopped");
    }

    private async Task ProcessJobAlertsAsync(CancellationToken cancellationToken)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var providerFactory = scope.ServiceProvider.GetRequiredService<IJobFetchProviderFactory>();

        var activeConfigurations = await dbContext.JobAlertConfigurations
            .Where(c => c.IsActive)
            .Include(c => c.ConfigurationProviders)
                .ThenInclude(cp => cp.JobAlertProvider)
            .ToListAsync(cancellationToken);

        if (activeConfigurations.Count == 0)
        {
            logger.LogDebugEvent(ModuleName, "no_active_configurations");
            return;
        }

        logger.LogInformationEvent(ModuleName, "processing_configurations",
            ("ConfigurationCount", activeConfigurations.Count));

        // Only fetch from RSS and API providers (exclude Scraping - handled by separate service)
        var providersToFetch = activeConfigurations
            .SelectMany(c => c.ConfigurationProviders)
            .Select(cp => cp.JobAlertProvider)
            .Where(p => p.FetchType != JobAlertFetchType.Scraping)
            .DistinctBy(p => p.Id)
            .ToList();

        logger.LogInformationEvent(ModuleName, "fetching_providers",
            ("ProviderCount", providersToFetch.Count));

        var fetchedJobsByProvider = new Dictionary<Guid, List<RawJobOffer>>();

        foreach (var provider in providersToFetch)
        {
            try
            {
                var fetcher = providerFactory.GetProvider(provider.Name);
                var jobs = await fetcher.FetchAsync(provider.Url, cancellationToken);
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

        // Enqueue new jobs for AI processing (on dedicated queue with max 2 workers)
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
        var providerIds = config.ConfigurationProviders.Select(cp => cp.JobAlertProviderId).ToList();
        var addedJobIds = new List<Guid>();

        foreach (var providerId in providerIds)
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
