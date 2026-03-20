using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.JobAlerts.Get;

public static class Endpoint
{
    public static void MapGetJobAlertConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/job-alerts/configurations/{id:guid}",
            async (Guid id, IDispatcher dispatcher) =>
                await dispatcher.Send(new GetJobAlertConfigurationQuery(id)))
            .WithName(nameof(JobAlertsEndpointNames.GetJobAlertConfiguration))
            .WithTags(nameof(JobAlertsTags.JobAlerts))
            .Produces<GetJobAlertConfigurationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}
