using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedinConfigurations.Update;

public static class Endpoint
{
    public static void MapUpdateLinkedinConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPut("/api/configurations/linkedin/{id:guid}", async (Guid id, UpdateLinkedinConfigurationCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command with { Id = id }))
            .WithName(nameof(LinkedinConfigurationsEndpointNames.UpdateLinkedinConfiguration))
            .WithTags(nameof(LinkedinConfigurationsTags.LinkedinConfigurations))
            .Produces<UpdateLinkedinConfigurationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}
