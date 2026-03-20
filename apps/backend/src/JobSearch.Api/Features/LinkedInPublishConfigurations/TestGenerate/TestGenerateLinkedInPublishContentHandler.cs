using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.AI;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.TestGenerate;

public class TestGenerateLinkedInPublishContentHandler(
    ApplicationDbContext dbContext,
    ILinkedInPublishAiService aiService)
    : IRequestHandler<TestGenerateLinkedInPublishContentCommand, IResult>
{
    public async Task<IResult> OnHandle(TestGenerateLinkedInPublishContentCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Url))
            return Results.BadRequest("URL is required");

        var configuration = await dbContext.LinkedInPublishConfigurations
            .FirstOrDefaultAsync(c => c.Id == request.ConfigurationId, cancellationToken);

        if (configuration is null)
            return Results.NotFound($"Configuration with id {request.ConfigurationId} not found");

        var generatedContent = await aiService.GeneratePublishContentAsync(
            request.Url,
            configuration.Instructions,
            cancellationToken);

        var response = new TestGenerateLinkedInPublishContentResponse(
            generatedContent,
            request.Url,
            configuration.Instructions);

        return Results.Ok(response);
    }
}
