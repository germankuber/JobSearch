using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishLinks.GetAll;

public static class Endpoint
{
    public static void MapGetAllLinkedInPublishLinksEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/linkedin-publish/configurations/{configurationId:guid}/links", async (Guid configurationId, IDispatcher dispatcher) =>
            await dispatcher.Send(new GetAllLinkedInPublishLinksQuery(configurationId)))
            .WithName(nameof(LinkedInPublishLinksEndpointNames.GetAllLinkedInPublishLinks))
            .WithTags(nameof(LinkedInPublishLinksTags.LinkedInPublishLinks))
            .Produces<GetAllLinkedInPublishLinksResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}
