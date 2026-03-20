using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.TestGenerate;

public static class Endpoint
{
    public static void MapTestGenerateLinkedInPublishContentEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/linkedin-publish/configurations/{configurationId:guid}/test-generate", async (Guid configurationId, TestGenerateLinkedInPublishContentCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command with { ConfigurationId = configurationId }))
            .WithName(nameof(LinkedInPublishConfigurationsEndpointNames.TestGenerateLinkedInPublishContent))
            .WithTags(nameof(LinkedInPublishConfigurationsTags.LinkedInPublishConfigurations))
            .Produces<TestGenerateLinkedInPublishContentResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);
}
