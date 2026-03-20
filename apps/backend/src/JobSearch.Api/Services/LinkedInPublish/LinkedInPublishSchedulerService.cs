using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.AI;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Services.LinkedInPublish;

public class LinkedInPublishSchedulerSettings
{
    public bool Enabled { get; set; } = true;
    public int IntervalMinutes { get; set; } = 10;
}

public class LinkedInPublishSchedulerService(
    IServiceProvider serviceProvider,
    IConfiguration configuration,
    ILogger<LinkedInPublishSchedulerService> logger) : BackgroundService
{
    private const string ModuleName = "LinkedInPublishScheduler";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = configuration.GetSection("LinkedInPublishScheduler").Get<LinkedInPublishSchedulerSettings>()
            ?? new LinkedInPublishSchedulerSettings();

        if (!settings.Enabled)
        {
            logger.LogInformation("[{Module}] Scheduler is disabled", ModuleName);
            return;
        }

        logger.LogInformation("[{Module}] Starting scheduler with interval of {Interval} minutes",
            ModuleName, settings.IntervalMinutes);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckAndPublishAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "[{Module}] Error during scheduled check", ModuleName);
            }

            await Task.Delay(TimeSpan.FromMinutes(settings.IntervalMinutes), stoppingToken);
        }

        logger.LogInformation("[{Module}] Scheduler stopped", ModuleName);
    }

    private async Task CheckAndPublishAsync(CancellationToken cancellationToken)
    {
        logger.LogDebug("[{Module}] Checking for pending publications...", ModuleName);

        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var aiService = scope.ServiceProvider.GetRequiredService<ILinkedInPublishAiService>();
        var postPublisher = scope.ServiceProvider.GetRequiredService<ILinkedInPostPublisher>();
        var structuredLogger = scope.ServiceProvider.GetRequiredService<IStructuredLogger<LinkedInPublishSchedulerService>>();

        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var currentTime = TimeOnly.FromDateTime(now);

        // Get all active configurations that should publish today
        var configurations = await dbContext.LinkedInPublishConfigurations
            .Where(c => c.IsActive)
            .Where(c => c.LastPublishDate != today) // Not published today
            .Where(c => c.PublishTime <= currentTime) // Publish time has passed
            .Include(c => c.Links.Where(l => !l.IsPublished).OrderBy(l => l.Order).Take(1))
            .ToListAsync(cancellationToken);

        if (configurations.Count == 0)
        {
            logger.LogDebug("[{Module}] No configurations require publishing at this time", ModuleName);
            return;
        }

        logger.LogInformation("[{Module}] Found {Count} configurations ready to publish", ModuleName, configurations.Count);

        foreach (var config in configurations)
        {
            var pendingLink = config.Links.FirstOrDefault();
            if (pendingLink is null)
            {
                logger.LogDebug("[{Module}] Configuration '{Name}' has no pending links to publish",
                    ModuleName, config.Name);
                continue;
            }

            try
            {
                structuredLogger.LogInformationEvent(ModuleName, "Publishing_Started",
                    ("ConfigurationId", config.Id),
                    ("ConfigurationName", config.Name),
                    ("LinkId", pendingLink.Id),
                    ("Url", pendingLink.Url));

                // Step 1: Generate content using AI
                var generatedContent = await aiService.GeneratePublishContentAsync(
                    pendingLink.Url,
                    config.Instructions,
                    cancellationToken);

                // Step 2: Publish to LinkedIn using browser automation
                var postUrl = await postPublisher.PublishPostAsync(generatedContent, cancellationToken);

                // Step 3: Mark as published
                pendingLink.IsPublished = true;
                pendingLink.PublishedAt = DateTime.UtcNow;
                pendingLink.PublishedContent = generatedContent;
                pendingLink.LinkedInPostUrl = postUrl;

                config.LastPublishDate = today;

                await dbContext.SaveChangesAsync(cancellationToken);

                structuredLogger.LogInformationEvent(ModuleName, "Publishing_Completed",
                    ("ConfigurationId", config.Id),
                    ("ConfigurationName", config.Name),
                    ("LinkId", pendingLink.Id),
                    ("Url", pendingLink.Url),
                    ("ContentLength", generatedContent.Length),
                    ("PostUrl", postUrl ?? "unknown"));
            }
            catch (Exception ex)
            {
                structuredLogger.LogErrorEvent(ex, ModuleName, "Publishing_Failed",
                    ("ConfigurationId", config.Id),
                    ("ConfigurationName", config.Name),
                    ("LinkId", pendingLink.Id),
                    ("Url", pendingLink.Url),
                    ("Error", ex.Message));
            }
        }
    }
}
