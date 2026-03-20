using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishLinks.Delete;

public static class Endpoint
{
    public static void MapDeleteLinkedInPublishLinkEndpoint(this IEndpointRouteBuilder app) =>
        app.MapDelete("/api/linkedin-publish/configurations/{configurationId:guid}/links/{id:guid}", async (Guid configurationId, Guid id, IDispatcher dispatcher) =>
            await dispatcher.Send(new DeleteLinkedInPublishLinkCommand(configurationId, id)))
            .WithName(nameof(LinkedInPublishLinksEndpointNames.DeleteLinkedInPublishLink))
            .WithTags(nameof(LinkedInPublishLinksTags.LinkedInPublishLinks))
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);
}
