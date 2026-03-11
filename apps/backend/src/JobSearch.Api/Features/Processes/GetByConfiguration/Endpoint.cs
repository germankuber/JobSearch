using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.Processes.GetByConfiguration;

public static class Endpoint
{
    public static void MapGetProcessesByConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/configurations/{configurationId:guid}/processes",
            async (Guid configurationId, IDispatcher dispatcher) =>
                await dispatcher.Send(new GetProcessesByConfigurationQuery(configurationId)))
            .WithName(nameof(ProcessesEndpointNames.GetProcessesByConfiguration))
            .WithTags(nameof(ProcessesTags.Processes))
            .Produces<GetProcessesByConfigurationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}
