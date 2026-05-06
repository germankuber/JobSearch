using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.JobAlerts.Run;

public static class Endpoint
{
    public static void MapRunJobAlertEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/job-alerts/configurations/{id:guid}/run",
            async (Guid id, IDispatcher dispatcher) =>
                await dispatcher.Send(new RunJobAlertCommand(id)))
            .WithName(nameof(JobAlertsEndpointNames.RunJobAlert))
            .WithTags(nameof(JobAlertsTags.JobAlerts))
            .Produces<RunJobAlertResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);
}
