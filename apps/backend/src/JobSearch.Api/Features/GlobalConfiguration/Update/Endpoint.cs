using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.GlobalConfiguration.Update;

public static class Endpoint
{
    public static void MapUpdateGlobalConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPut("/api/global-configuration", async (UpdateGlobalConfigurationCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command))
            .WithName(nameof(GlobalConfigurationEndpointNames.UpdateGlobalConfiguration))
            .WithTags(nameof(GlobalConfigurationTags.GlobalConfiguration))
            .Produces<UpdateGlobalConfigurationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}
