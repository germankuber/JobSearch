using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.TestReply;

public static class Endpoint
{
    public static void MapTestAiReplyEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/configurations/twitter-feed/test-reply", async (TestTwitterAiReplyCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command))
            .WithName(nameof(TwitterFeedConfigurationsEndpointNames.TestTwitterAiReply))
            .WithTags(nameof(TwitterFeedConfigurationsTags.TwitterFeedConfigurations))
            .Produces<TestTwitterAiReplyResponse>(StatusCodes.Status200OK);
}
