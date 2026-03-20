using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.AI;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.TestComment;

public class TestAiCommentHandler(ILinkedInFeedAiService aiService)
    : IRequestHandler<TestAiCommentCommand, IResult>
{
    public async Task<IResult> OnHandle(TestAiCommentCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.PostText))
        {
            return Results.BadRequest("Post text is required");
        }

        if (string.IsNullOrWhiteSpace(request.Instructions))
        {
            return Results.BadRequest("Instructions are required");
        }

        var generatedComment = await aiService.GenerateCommentAsync(
            request.PostText,
            request.Instructions,
            cancellationToken);

        var postPreview = request.PostText.Length > 100
            ? request.PostText[..100] + "..."
            : request.PostText;

        var response = new TestAiCommentResponse(generatedComment, postPreview);

        return Results.Ok(response);
    }
}
