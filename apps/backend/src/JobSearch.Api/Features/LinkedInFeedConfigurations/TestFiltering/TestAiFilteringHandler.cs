using JobSearch.Api.Interfaces;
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

        if (string.IsNullOrWhiteSpace(request.Instructions))
        {
            return Results.BadRequest("Instructions are required");
        }

        var relevancePercentage = await aiService.EvaluatePostRelevanceAsync(
            request.PostText,
            request.Instructions,
            cancellationToken);

        var postPreview = request.PostText.Length > 100
            ? request.PostText[..100] + "..."
            : request.PostText;

        var response = new TestAiFilteringResponse(relevancePercentage, postPreview);

        return Results.Ok(response);
    }
}
