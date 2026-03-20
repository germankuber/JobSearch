using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishLinks.Create;

public static class Endpoint
{
    public static void MapCreateLinkedInPublishLinkEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/linkedin-publish/configurations/{configurationId:guid}/links", async (Guid configurationId, CreateLinkedInPublishLinkCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command with { ConfigurationId = configurationId }))
            .WithName(nameof(LinkedInPublishLinksEndpointNames.CreateLinkedInPublishLink))
            .WithTags(nameof(LinkedInPublishLinksTags.LinkedInPublishLinks))
            .Produces<CreateLinkedInPublishLinkResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);
}
