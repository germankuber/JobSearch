using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.TestGeneratePreview;

public static class Endpoint
{
    public static void MapTestGeneratePreviewEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/linkedin-publish/test-generate-preview", async (TestGeneratePreviewCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command))
            .WithName(nameof(LinkedInPublishConfigurationsEndpointNames.TestGeneratePreview))
            .WithTags(nameof(LinkedInPublishConfigurationsTags.LinkedInPublishConfigurations))
            .Produces<TestGeneratePreviewResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);
}
