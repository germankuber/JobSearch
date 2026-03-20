using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.TestComment;

public static class Endpoint
{
    public static void MapTestAiCommentEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/linkedin-feed-configurations/test-comment",
            async (TestAiCommentCommand command, IDispatcher dispatcher) =>
                await dispatcher.Send(command))
            .WithName(nameof(LinkedInFeedConfigurationsEndpointNames.TestAiComment))
            .WithTags(nameof(LinkedInFeedConfigurationsTags.LinkedInFeedConfigurations))
            .Produces<TestAiCommentResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);
}
