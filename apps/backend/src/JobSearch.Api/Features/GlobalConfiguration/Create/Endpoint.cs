using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.GlobalConfiguration.Create;

public static class Endpoint
{
    public static void MapCreateGlobalConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/global-configuration", async (CreateGlobalConfigurationCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command))
            .WithName(nameof(GlobalConfigurationEndpointNames.CreateGlobalConfiguration))
            .WithTags(nameof(GlobalConfigurationTags.GlobalConfiguration))
            .Produces<CreateGlobalConfigurationResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status409Conflict);
}
