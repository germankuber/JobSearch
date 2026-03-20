using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishLinks.Reorder;

public static class ReorderLinkedInPublishLinksEndpoint
{
    public static void MapReorderLinkedInPublishLinksEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPut(
                "/api/linkedin-publish/configurations/{configurationId:guid}/links/reorder",
                async (Guid configurationId, ReorderLinkedInPublishLinksCommand command, IDispatcher dispatcher) =>
                    await dispatcher.Send(command with { ConfigurationId = configurationId }))
            .WithName(nameof(LinkedInPublishLinksEndpointNames.ReorderLinkedInPublishLinks))
            .WithTags(nameof(LinkedInPublishLinksTags.LinkedInPublishLinks))
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);
}
