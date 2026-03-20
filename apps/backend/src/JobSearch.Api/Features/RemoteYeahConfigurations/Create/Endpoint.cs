using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RemoteYeahConfigurations.Create;

public static class Endpoint
{
    public static void MapCreateRemoteYeahConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/configurations/remoteyeah", async (CreateRemoteYeahConfigurationCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command))
            .WithName(nameof(RemoteYeahConfigurationsEndpointNames.CreateRemoteYeahConfiguration))
            .WithTags(nameof(RemoteYeahConfigurationsTags.RemoteYeahConfigurations))
            .Produces<CreateRemoteYeahConfigurationResponse>(StatusCodes.Status201Created);
}
