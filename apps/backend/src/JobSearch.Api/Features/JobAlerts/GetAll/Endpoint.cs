using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.JobAlerts.GetAll;

public static class Endpoint
{
    public static void MapGetAllJobAlertConfigurationsEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/job-alerts/configurations", async (IDispatcher dispatcher) =>
            await dispatcher.Send(new GetAllJobAlertConfigurationsQuery()))
            .WithName(nameof(JobAlertsEndpointNames.GetAllJobAlertConfigurations))
            .WithTags(nameof(JobAlertsTags.JobAlerts))
            .Produces<GetAllJobAlertConfigurationsResponse>(StatusCodes.Status200OK);
}
