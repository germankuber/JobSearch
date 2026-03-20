using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RemoteYeahConfigurations.Update;

public static class Endpoint
{
    public static void MapUpdateRemoteYeahConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPut("/api/configurations/remoteyeah/{id:guid}", async (Guid id, UpdateRemoteYeahConfigurationCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command with { Id = id }))
            .WithName(nameof(RemoteYeahConfigurationsEndpointNames.UpdateRemoteYeahConfiguration))
            .WithTags(nameof(RemoteYeahConfigurationsTags.RemoteYeahConfigurations))
            .Produces<UpdateRemoteYeahConfigurationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}
