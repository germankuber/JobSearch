using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RemoteYeahConfigurations.GetById;

public static class Endpoint
{
    public static void MapGetRemoteYeahConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/configurations/remoteyeah/{id:guid}", async (Guid id, IDispatcher dispatcher) =>
            await dispatcher.Send(new GetRemoteYeahConfigurationQuery(id)))
            .WithName(nameof(RemoteYeahConfigurationsEndpointNames.GetRemoteYeahConfiguration))
            .WithTags(nameof(RemoteYeahConfigurationsTags.RemoteYeahConfigurations))
            .Produces<GetRemoteYeahConfigurationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}
