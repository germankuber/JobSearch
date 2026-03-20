using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.GlobalConfiguration.Get;

public static class Endpoint
{
    public static void MapGetGlobalConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/global-configuration", async (IDispatcher dispatcher) =>
            await dispatcher.Send(new GetGlobalConfigurationQuery()))
            .WithName(nameof(GlobalConfigurationEndpointNames.GetGlobalConfiguration))
            .WithTags(nameof(GlobalConfigurationTags.GlobalConfiguration))
            .Produces<GetGlobalConfigurationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}
