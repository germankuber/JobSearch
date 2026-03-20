using System.Security.Cryptography;
using System.Text;
using JobSearch.BackgroundServices.JobAlerts.Providers;
using JobSearch.Data;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace JobSearch.BackgroundServices.JobAlerts;

public class JobAlertBackgroundService : BackgroundService
{
    private const string ModuleName = "job_alerts";

    private readonly IServiceProvider _serviceProvider;
    private readonly IStructuredLogger<JobAlertBackgroundService> _logger;
    private readonly TimeSpan _pollingInterval = TimeSpan.FromMinutes(1);

    public JobAlertBackgroundService(
        IServiceProvider serviceProvider,
        IStructuredLogger<JobAlertBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformationEvent(ModuleName, "service_started");

        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessJobAlertsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogErrorEvent(ex, ModuleName, "processing_error");
            }

            await Task.Delay(_pollingInterval, stoppingToken);
        }

        _logger.LogInformationEvent(ModuleName, "service_stopped");
    }

    private async Task ProcessJobAlertsAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var providerFactory = scope.ServiceProvider.GetRequiredService<IJobFetchProviderFactory>();

        var activeConfigurations = await dbContext.JobAlertConfigurations
            .Where(c => c.IsActive)
            .Include(c => c.ConfigurationProviders)
                .ThenInclude(cp => cp.JobAlertProvider)
            .ToListAsync(cancellationToken);

        if (activeConfigurations.Count == 0)
        {
            _logger.LogDebugEvent(ModuleName, "no_active_configurations");
            return;
        }

        _logger.LogInformationEvent(ModuleName, "processing_configurations",
            ("ConfigurationCount", activeConfigurations.Count));

        var providersToFetch = activeConfigurations
            .SelectMany(c => c.ConfigurationProviders)
            .Select(cp => cp.JobAlertProvider)
            .DistinctBy(p => p.Id)
            .ToList();

        _logger.LogInformationEvent(ModuleName, "fetching_providers",
            ("ProviderCount", providersToFetch.Count));

        var fetchedJobsByProvider = new Dictionary<Guid, List<RawJobOffer>>();

        foreach (var provider in providersToFetch)
        {
            try
            {
                var fetcher = providerFactory.GetProvider(provider.Name);
                var jobs = await fetcher.FetchAsync(provider.Url, cancellationToken);
                fetchedJobsByProvider[provider.Id] = jobs.ToList();

                _logger.LogInformationEvent(ModuleName, "provider_fetch_completed",
                    ("ProviderId", provider.Id),
                    ("ProviderName", provider.Name.ToString()),
                    ("JobCount", fetchedJobsByProvider[provider.Id].Count));
            }
            catch (Exception ex)
            {
                _logger.LogErrorEvent(ex, ModuleName, "provider_fetch_error",
                    ("ProviderId", provider.Id),
                    ("ProviderName", provider.Name.ToString()));
                fetchedJobsByProvider[provider.Id] = [];
            }
        }

        foreach (var config in activeConfigurations)
        {
            await ProcessConfigurationJobsAsync(
                dbContext,
                config,
                fetchedJobsByProvider,
                cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task ProcessConfigurationJobsAsync(
        ApplicationDbContext dbContext,
        JobAlertConfiguration config,
        Dictionary<Guid, List<RawJobOffer>> fetchedJobsByProvider,
        CancellationToken cancellationToken)
    {
        var providerIds = config.ConfigurationProviders.Select(cp => cp.JobAlertProviderId).ToList();
        var jobsAdded = 0;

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

                var jobOffer = new JobOffer
                {
                    Id = Guid.NewGuid(),
                    Title = job.Title,
                    Url = job.Url,
                    UrlHash = urlHash,
                    RawContent = job.RawContent,
                    Source = provider.Name.ToString(),
                    IsProcessed = false,
                    IsMatched = false,
                    ScorePercentage = null,
                    AiReasoning = null,
                    FetchedAt = DateTime.UtcNow,
                    ProcessedAt = null,
                    JobAlertConfigurationId = config.Id,
                    JobAlertProviderId = providerId
                };

                dbContext.JobOffers.Add(jobOffer);
                jobsAdded++;
            }
        }

        if (jobsAdded > 0)
        {
            _logger.LogInformationEvent(ModuleName, "jobs_added_to_configuration",
                ("ConfigurationId", config.Id),
                ("ConfigurationName", config.Name),
                ("JobsAdded", jobsAdded));
        }
    }

    private static string ComputeUrlHash(string url)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(url.ToLowerInvariant()));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
