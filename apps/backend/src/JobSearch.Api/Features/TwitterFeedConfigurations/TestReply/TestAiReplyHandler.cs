using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.AI;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.TestReply;

public class TestAiReplyHandler(ITwitterFeedAiService aiService)
    : IRequestHandler<TestTwitterAiReplyCommand, IResult>
{
    public async Task<IResult> OnHandle(TestTwitterAiReplyCommand request, CancellationToken cancellationToken)
    {
        var generatedReply = await aiService.GenerateReplyAsync(
            request.TweetText,
            request.Instructions,
            cancellationToken);

        return Results.Ok(new TestTwitterAiReplyResponse(generatedReply));
    }
}
