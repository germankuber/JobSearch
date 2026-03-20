using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.JobAlerts.TestFiltering;

public static class Endpoint
{
    public static void MapTestJobAlertFilteringEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/job-alerts/test-filtering",
            async (TestJobAlertFilteringCommand command, IDispatcher dispatcher) =>
                await dispatcher.Send(command))
            .WithName(nameof(JobAlertsEndpointNames.TestJobAlertFiltering))
            .WithTags(nameof(JobAlertsTags.JobAlerts))
            .Produces<TestJobAlertFilteringResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);
}
