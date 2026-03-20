using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.Update;

public static class Endpoint
{
    public static void MapUpdateLinkedInPublishConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPut("/api/linkedin-publish/configurations/{id:guid}", async (Guid id, UpdateLinkedInPublishConfigurationCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command with { Id = id }))
            .WithName(nameof(LinkedInPublishConfigurationsEndpointNames.UpdateLinkedInPublishConfiguration))
            .WithTags(nameof(LinkedInPublishConfigurationsTags.LinkedInPublishConfigurations))
            .Produces<UpdateLinkedInPublishConfigurationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);
}
