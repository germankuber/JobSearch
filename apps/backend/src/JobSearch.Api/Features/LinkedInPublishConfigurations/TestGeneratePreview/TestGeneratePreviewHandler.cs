using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.AI;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.TestGeneratePreview;

public class TestGeneratePreviewHandler(ILinkedInPublishAiService aiService)
    : IRequestHandler<TestGeneratePreviewCommand, IResult>
{
    public async Task<IResult> OnHandle(TestGeneratePreviewCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Url))
            return Results.BadRequest("URL is required");

        if (string.IsNullOrWhiteSpace(request.Instructions))
            return Results.BadRequest("Instructions are required");

        var generatedContent = await aiService.GeneratePublishContentAsync(
            request.Url,
            request.Instructions,
            cancellationToken);

        var response = new TestGeneratePreviewResponse(
            generatedContent,
            request.Url);

        return Results.Ok(response);
    }
}
