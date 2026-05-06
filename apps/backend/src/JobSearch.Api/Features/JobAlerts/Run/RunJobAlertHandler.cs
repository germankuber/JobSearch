using JobSearch.Api.Interfaces;
using JobSearch.BackgroundServices.JobAlerts;
using JobSearch.Data;
using JobSearch.Infrastructure.Logging;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.JobAlerts.Run;

public class RunJobAlertHandler(
    IJobAlertExecutor executor,
    ApplicationDbContext dbContext,
    IStructuredLogger<RunJobAlertHandler> logger)
    : IRequestHandler<RunJobAlertCommand, IResult>
{
    private const string ModuleName = "job_alerts.run";

    public async Task<IResult> OnHandle(RunJobAlertCommand request, CancellationToken cancellationToken)
    {
        var exists = await dbContext.JobAlertConfigurations
            .AnyAsync(c => c.Id == request.Id, cancellationToken);

        if (!exists)
        {
            return Results.NotFound($"Job alert configuration {request.Id} not found");
        }

        try
        {
            var result = await executor.ExecuteAsync(
                request.Id,
                JobAlertExecutionScope.All,
                cancellationToken);

            var response = new RunJobAlertResponse(
                request.Id,
                result.ProvidersFetched,
                result.JobsFetched,
                result.JobsAdded,
                result.JobsEnqueued);

            return Results.Ok(response);
        }
        catch (AlertAlreadyRunningException)
        {
            logger.LogWarningEvent(ModuleName, "alert_already_running",
                ("ConfigurationId", request.Id));
            return Results.Conflict(new { message = "This alert is already running. Please wait for it to finish." });
        }
        catch (TimeoutException ex)
        {
            logger.LogWarningEvent(ModuleName, "alert_execution_timeout",
                ("ConfigurationId", request.Id),
                ("Error", ex.Message));
            return Results.Json(
                new { message = "Execution exceeded the timeout. A provider may be slow or unresponsive." },
                statusCode: StatusCodes.Status504GatewayTimeout);
        }
    }
}
