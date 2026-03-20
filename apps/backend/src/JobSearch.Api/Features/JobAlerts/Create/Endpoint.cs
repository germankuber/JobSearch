using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.JobAlerts.Create;

public static class Endpoint
{
    public static void MapCreateJobAlertConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/job-alerts/configurations", async (CreateJobAlertConfigurationCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command))
            .WithName(nameof(JobAlertsEndpointNames.CreateJobAlertConfiguration))
            .WithTags(nameof(JobAlertsTags.JobAlerts))
            .Produces<CreateJobAlertConfigurationResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest);
}
