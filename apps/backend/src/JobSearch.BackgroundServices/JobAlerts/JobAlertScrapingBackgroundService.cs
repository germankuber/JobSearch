using JobSearch.Infrastructure.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace JobSearch.BackgroundServices.JobAlerts;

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

        try
        {
            await RunCycleAsync(stoppingToken);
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
                await RunCycleAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogErrorEvent(ex, ModuleName, "processing_error");
            }
        }

        logger.LogInformationEvent(ModuleName, "service_stopped");
    }

    private async Task RunCycleAsync(CancellationToken cancellationToken)
    {
        using var scope = serviceProvider.CreateScope();
        var executor = scope.ServiceProvider.GetRequiredService<IJobAlertExecutor>();
        await executor.ExecuteAllActiveAsync(JobAlertExecutionScope.Scraping, cancellationToken);
    }
}
