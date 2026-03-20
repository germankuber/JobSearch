using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishLinks.Update;

public static class Endpoint
{
    public static void MapUpdateLinkedInPublishLinkEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPut("/api/linkedin-publish/configurations/{configurationId:guid}/links/{id:guid}", async (Guid configurationId, Guid id, UpdateLinkedInPublishLinkCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command with { ConfigurationId = configurationId, Id = id }))
            .WithName(nameof(LinkedInPublishLinksEndpointNames.UpdateLinkedInPublishLink))
            .WithTags(nameof(LinkedInPublishLinksTags.LinkedInPublishLinks))
            .Produces<UpdateLinkedInPublishLinkResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);
}
