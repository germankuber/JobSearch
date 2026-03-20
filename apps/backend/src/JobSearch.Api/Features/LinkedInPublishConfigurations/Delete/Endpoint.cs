using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.Delete;

public static class Endpoint
{
    public static void MapDeleteLinkedInPublishConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapDelete("/api/linkedin-publish/configurations/{id:guid}", async (Guid id, IDispatcher dispatcher) =>
            await dispatcher.Send(new DeleteLinkedInPublishConfigurationCommand(id)))
            .WithName(nameof(LinkedInPublishConfigurationsEndpointNames.DeleteLinkedInPublishConfiguration))
            .WithTags(nameof(LinkedInPublishConfigurationsTags.LinkedInPublishConfigurations))
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);
}
