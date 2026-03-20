using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.JobAlerts.GetAllProviders;

public static class Endpoint
{
    public static void MapGetAllJobAlertProvidersEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/job-alerts/providers", async (IDispatcher dispatcher) =>
            await dispatcher.Send(new GetAllJobAlertProvidersQuery()))
            .WithName(nameof(JobAlertsEndpointNames.GetAllJobAlertProviders))
            .WithTags(nameof(JobAlertsTags.JobAlerts))
            .Produces<GetAllJobAlertProvidersResponse>(StatusCodes.Status200OK);
}
