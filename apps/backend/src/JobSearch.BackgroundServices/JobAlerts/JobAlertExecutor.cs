using System.Collections.Concurrent;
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
using Microsoft.Extensions.Options;

namespace JobSearch.BackgroundServices.JobAlerts;

public record JobAlertExecutionResult(
    int ProvidersFetched,
    int JobsFetched,
    int JobsAdded,
    int JobsEnqueued);

public interface IJobAlertExecutor
{
    Task<JobAlertExecutionResult> ExecuteAsync(
        Guid configurationId,
        JobAlertExecutionScope scope,
        CancellationToken cancellationToken);

    Task<List<JobAlertExecutionResult>> ExecuteAllActiveAsync(
        JobAlertExecutionScope scope,
        CancellationToken cancellationToken);
}

public enum JobAlertExecutionScope
{
    RssAndApi,
    Scraping,
    All
}

public class AlertAlreadyRunningException(Guid configurationId)
    : InvalidOperationException($"Job alert {configurationId} is already running");

public class JobAlertExecutor(
    IServiceProvider serviceProvider,
    IOptions<JobAlertsSettings> settings,
    IStructuredLogger<JobAlertExecutor> logger) : IJobAlertExecutor
{
    private const string ModuleName = "job_alerts.executor";

    private static readonly TimeSpan ExecutionTimeout = TimeSpan.FromMinutes(5);

    private static readonly ConcurrentDictionary<Guid, byte> RunningConfigurations = new();

    public async Task<JobAlertExecutionResult> ExecuteAsync(
        Guid configurationId,
        JobAlertExecutionScope scope,
        CancellationToken cancellationToken)
    {
        if (!RunningConfigurations.TryAdd(configurationId, 0))
        {
            throw new AlertAlreadyRunningException(configurationId);
        }

        try
        {
            using var dbScope = serviceProvider.CreateScope();
            var dbContext = dbScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var providerFactory = dbScope.ServiceProvider.GetRequiredService<IJobFetchProviderFactory>();

            var configuration = await dbContext.JobAlertConfigurations
                .Include(c => c.ConfigurationProviders)
                    .ThenInclude(cp => cp.JobAlertProvider)
                .FirstOrDefaultAsync(c => c.Id == configurationId, cancellationToken);

            if (configuration is null)
            {
                throw new InvalidOperationException($"Job alert configuration {configurationId} not found");
            }

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(ExecutionTimeout);

            try
            {
                return await ExecuteConfigurationAsync(
                    dbContext,
                    providerFactory,
                    configuration,
                    scope,
                    timeoutCts.Token);
            }
            catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
                logger.LogWarningEvent(ModuleName, "execution_timeout",
                    ("ConfigurationId", configurationId),
                    ("TimeoutMinutes", ExecutionTimeout.TotalMinutes));
                throw new TimeoutException(
                    $"Job alert {configurationId} exceeded the {ExecutionTimeout.TotalMinutes} minute execution timeout");
            }
        }
        finally
        {
            RunningConfigurations.TryRemove(configurationId, out _);
        }
    }

    public async Task<List<JobAlertExecutionResult>> ExecuteAllActiveAsync(
        JobAlertExecutionScope scope,
        CancellationToken cancellationToken)
    {
        using var dbScope = serviceProvider.CreateScope();
        var dbContext = dbScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var providerFactory = dbScope.ServiceProvider.GetRequiredService<IJobFetchProviderFactory>();

        var query = dbContext.JobAlertConfigurations
            .Where(c => c.IsActive)
            .Include(c => c.ConfigurationProviders)
                .ThenInclude(cp => cp.JobAlertProvider)
            .AsQueryable();

        if (scope == JobAlertExecutionScope.Scraping)
        {
            query = query.Where(c =>
                c.ConfigurationProviders.Any(cp => cp.JobAlertProvider.FetchType == JobAlertFetchType.Scraping));
        }

        var configurations = await query.ToListAsync(cancellationToken);

        var results = new List<JobAlertExecutionResult>(configurations.Count);

        foreach (var configuration in configurations)
        {
            if (!RunningConfigurations.TryAdd(configuration.Id, 0))
            {
                logger.LogInformationEvent(ModuleName, "configuration_skipped_already_running",
                    ("ConfigurationId", configuration.Id));
                continue;
            }

            try
            {
                var result = await ExecuteConfigurationAsync(
                    dbContext,
                    providerFactory,
                    configuration,
                    scope,
                    cancellationToken);
                results.Add(result);
            }
            catch (Exception ex)
            {
                logger.LogErrorEvent(ex, ModuleName, "configuration_execution_error",
                    ("ConfigurationId", configuration.Id));
            }
            finally
            {
                RunningConfigurations.TryRemove(configuration.Id, out _);
            }
        }

        return results;
    }

    private async Task<JobAlertExecutionResult> ExecuteConfigurationAsync(
        ApplicationDbContext dbContext,
        IJobFetchProviderFactory providerFactory,
        JobAlertConfiguration configuration,
        JobAlertExecutionScope scope,
        CancellationToken cancellationToken)
    {
        var providers = configuration.ConfigurationProviders
            .Select(cp => cp.JobAlertProvider)
            .Where(p => MatchesScope(p.FetchType, scope))
            .DistinctBy(p => p.Id)
            .ToList();

        logger.LogInformationEvent(ModuleName, "configuration_execution_started",
            ("ConfigurationId", configuration.Id),
            ("ConfigurationName", configuration.Name),
            ("Scope", scope.ToString()),
            ("ProviderCount", providers.Count));

        if (providers.Count == 0)
        {
            return new JobAlertExecutionResult(0, 0, 0, 0);
        }

        var fetchedJobsByProvider = await FetchAllProvidersAsync(
            providerFactory,
            configuration,
            providers,
            cancellationToken);

        var totalFetched = fetchedJobsByProvider.Values.Sum(jobs => jobs.Count);

        var addedIds = await PersistNewJobsAsync(
            dbContext,
            configuration,
            providers,
            fetchedJobsByProvider,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        var enqueuedCount = EnqueueForProcessing(addedIds);

        logger.LogInformationEvent(ModuleName, "configuration_execution_completed",
            ("ConfigurationId", configuration.Id),
            ("ProvidersFetched", providers.Count),
            ("JobsFetched", totalFetched),
            ("JobsAdded", addedIds.Count),
            ("JobsEnqueued", enqueuedCount));

        return new JobAlertExecutionResult(
            providers.Count,
            totalFetched,
            addedIds.Count,
            enqueuedCount);
    }

    private async Task<Dictionary<Guid, List<RawJobOffer>>> FetchAllProvidersAsync(
        IJobFetchProviderFactory providerFactory,
        JobAlertConfiguration configuration,
        List<JobAlertProvider> providers,
        CancellationToken cancellationToken)
    {
        var maxJobAgeDays = settings.Value.ScrapingMaxJobAgeDays;
        var fetchedJobsByProvider = new Dictionary<Guid, List<RawJobOffer>>();

        foreach (var provider in providers)
        {
            try
            {
                var fetcher = providerFactory.GetProvider(provider.Name);

                IEnumerable<RawJobOffer> jobs;
                if (provider.FetchType == JobAlertFetchType.Scraping &&
                    fetcher is IScrapingJobFetchProvider scrapingFetcher)
                {
                    jobs = await scrapingFetcher.FetchWithPaginationAsync(
                        provider.Url,
                        maxJobAgeDays,
                        cancellationToken);
                }
                else
                {
                    jobs = await fetcher.FetchAsync(provider.Url, configuration, cancellationToken);
                }

                fetchedJobsByProvider[provider.Id] = [.. jobs];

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

        return fetchedJobsByProvider;
    }

    private static async Task<List<Guid>> PersistNewJobsAsync(
        ApplicationDbContext dbContext,
        JobAlertConfiguration configuration,
        List<JobAlertProvider> providers,
        Dictionary<Guid, List<RawJobOffer>> fetchedJobsByProvider,
        CancellationToken cancellationToken)
    {
        // Load all existing hashes for this configuration once. Tracking new ones in the same set
        // prevents duplicates between providers in the same run (same job URL listed in 2+ sources).
        var seenHashes = await dbContext.JobOffers
            .Where(j => j.JobAlertConfigurationId == configuration.Id)
            .Select(j => j.UrlHash)
            .ToHashSetAsync(cancellationToken);

        var addedJobIds = new List<Guid>();

        foreach (var provider in providers)
        {
            if (!fetchedJobsByProvider.TryGetValue(provider.Id, out var jobs))
            {
                continue;
            }

            foreach (var job in jobs)
            {
                if (string.IsNullOrWhiteSpace(job.Url))
                {
                    continue;
                }

                var urlHash = ComputeUrlHash(job.Url);

                if (!seenHashes.Add(urlHash))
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
                    JobAlertConfigurationId = configuration.Id,
                    JobAlertProviderId = provider.Id
                };

                dbContext.JobOffers.Add(jobOffer);
                addedJobIds.Add(jobOfferId);
            }
        }

        return addedJobIds;
    }

    private static int EnqueueForProcessing(IReadOnlyCollection<Guid> jobOfferIds)
    {
        if (jobOfferIds.Count == 0)
        {
            return 0;
        }

        var client = new BackgroundJobClient();
        foreach (var jobOfferId in jobOfferIds)
        {
            client.Create<IJobOfferProcessor>(
                processor => processor.ProcessAsync(jobOfferId, CancellationToken.None),
                new Hangfire.States.EnqueuedState(HangfireQueues.JobOfferProcessing));
        }

        return jobOfferIds.Count;
    }

    private static bool MatchesScope(JobAlertFetchType fetchType, JobAlertExecutionScope scope) =>
        scope switch
        {
            JobAlertExecutionScope.All => true,
            JobAlertExecutionScope.Scraping => fetchType == JobAlertFetchType.Scraping,
            JobAlertExecutionScope.RssAndApi => fetchType != JobAlertFetchType.Scraping,
            _ => false
        };

    private static string ComputeUrlHash(string url)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(url.ToLowerInvariant()));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
