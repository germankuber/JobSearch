using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.AI;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.TestFiltering;

public class TestAiFilteringHandler(ILinkedInFeedAiService aiService)
    : IRequestHandler<TestAiFilteringCommand, IResult>
{
    public async Task<IResult> OnHandle(TestAiFilteringCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.PostText))
        {
            return Results.BadRequest("Post text is required");
        }

        var hasAnyInstructions = !string.IsNullOrWhiteSpace(request.GeneralInstructions) ||
                                  !string.IsNullOrWhiteSpace(request.LikeInstructions) ||
                                  !string.IsNullOrWhiteSpace(request.CommentInstructions) ||
                                  !string.IsNullOrWhiteSpace(request.ShareInstructions) ||
                                  !string.IsNullOrWhiteSpace(request.ShareWithCommentInstructions);

        if (!hasAnyInstructions)
        {
            return Results.BadRequest("At least one instruction (general or per-action) is required");
        }

        var filterRequest = new MultiFilterRequest(
            request.GeneralInstructions,
            request.LikeInstructions,
            request.CommentInstructions,
            request.ShareInstructions,
            request.ShareWithCommentInstructions);

        var result = await aiService.EvaluatePostMultiFilterAsync(
            request.PostText,
            filterRequest,
            cancellationToken);

        var postPreview = request.PostText.Length > 100
            ? request.PostText[..100] + "..."
            : request.PostText;

        var threshold = request.Threshold;

        var response = new TestAiFilteringResponse(
            postPreview,
            threshold,
            result.GeneralScore,
            result.GeneralScore.HasValue && result.GeneralScore.Value >= threshold,
            result.LikeScore,
            result.LikeScore.HasValue && result.LikeScore.Value >= threshold,
            result.CommentScore,
            result.CommentScore.HasValue && result.CommentScore.Value >= threshold,
            result.ShareScore,
            result.ShareScore.HasValue && result.ShareScore.Value >= threshold,
            result.ShareWithCommentScore,
            result.ShareWithCommentScore.HasValue && result.ShareWithCommentScore.Value >= threshold);

        return Results.Ok(response);
    }
}
