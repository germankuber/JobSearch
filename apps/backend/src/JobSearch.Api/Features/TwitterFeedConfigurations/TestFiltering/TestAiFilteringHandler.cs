using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.AI;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.TestFiltering;

public class TestAiFilteringHandler(ITwitterFeedAiService aiService)
    : IRequestHandler<TestTwitterAiFilteringCommand, IResult>
{
    public async Task<IResult> OnHandle(TestTwitterAiFilteringCommand request, CancellationToken cancellationToken)
    {
        var filterRequest = new TwitterMultiFilterRequest(
            request.GeneralInstructions,
            request.LikeInstructions,
            request.ReplyInstructions,
            request.RetweetInstructions,
            request.QuoteTweetInstructions);

        var result = await aiService.EvaluateTweetMultiFilterAsync(
            request.TweetText,
            filterRequest,
            cancellationToken);

        var response = new TestTwitterAiFilteringResponse(
            result.GeneralScore,
            result.LikeScore,
            result.ReplyScore,
            result.RetweetScore,
            result.QuoteTweetScore);

        return Results.Ok(response);
    }
}
