using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishLinks.PublishNow;

public static class Endpoint
{
    public static void MapPublishNowLinkedInPublishLinkEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/linkedin-publish/{configurationId:guid}/links/{linkId:guid}/publish-now",
            async (Guid configurationId, Guid linkId, IDispatcher dispatcher) =>
                await dispatcher.Send(new PublishNowLinkedInPublishLinkCommand(configurationId, linkId)))
            .WithName(nameof(LinkedInPublishLinksEndpointNames.PublishNowLinkedInPublishLink))
            .WithTags(nameof(LinkedInPublishLinksTags.LinkedInPublishLinks))
            .Produces<PublishNowLinkedInPublishLinkResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);
}
