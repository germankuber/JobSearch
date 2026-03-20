using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.AI;
using JobSearch.Api.Services.LinkedInPublish;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedInPublishLinks.PublishNow;

public class PublishNowLinkedInPublishLinkHandler(
    ApplicationDbContext dbContext,
    ILinkedInPublishAiService aiService,
    ILinkedInPostPublisher postPublisher,
    IStructuredLogger<PublishNowLinkedInPublishLinkHandler> logger) : IRequestHandler<PublishNowLinkedInPublishLinkCommand, IResult>
{
    private const string ModuleName = "LinkedInPublishNow";

    public async Task<IResult> OnHandle(PublishNowLinkedInPublishLinkCommand request, CancellationToken cancellationToken)
    {
        var link = await dbContext.LinkedInPublishLinks
            .Include(l => l.Configuration)
            .FirstOrDefaultAsync(l => l.Id == request.LinkId && l.ConfigurationId == request.ConfigurationId, cancellationToken);

        if (link is null)
            return Results.NotFound(new { Message = "Link not found" });

        if (link.IsPublished)
            return Results.BadRequest(new { Message = "Link is already published" });

        logger.LogInformationEvent(ModuleName, "ManualPublishing_Started",
            ("ConfigurationId", request.ConfigurationId),
            ("LinkId", request.LinkId),
            ("Url", link.Url));

        try
        {
            // Step 1: Generate content using AI
            var generatedContent = await aiService.GeneratePublishContentAsync(
                link.Url,
                link.Configuration.Instructions,
                cancellationToken);

            logger.LogInformationEvent(ModuleName, "ContentGenerated",
                ("ContentLength", generatedContent.Length));

            // Step 2: Publish to LinkedIn using browser automation
            var postUrl = await postPublisher.PublishPostAsync(generatedContent, cancellationToken);

            // Step 3: Mark as published
            link.IsPublished = true;
            link.PublishedAt = DateTime.UtcNow;
            link.PublishedContent = generatedContent;
            link.LinkedInPostUrl = postUrl;

            await dbContext.SaveChangesAsync(cancellationToken);

            logger.LogInformationEvent(ModuleName, "ManualPublishing_Completed",
                ("ConfigurationId", request.ConfigurationId),
                ("LinkId", request.LinkId),
                ("Url", link.Url),
                ("ContentLength", generatedContent.Length),
                ("PostUrl", postUrl ?? "unknown"));

            var response = new PublishNowLinkedInPublishLinkResponse(
                link.Id,
                link.Url,
                link.Title,
                link.IsPublished,
                link.PublishedAt,
                link.PublishedContent,
                link.LinkedInPostUrl);

            return Results.Ok(response);
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, ModuleName, "ManualPublishing_Failed",
                ("ConfigurationId", request.ConfigurationId),
                ("LinkId", request.LinkId),
                ("Url", link.Url),
                ("Error", ex.Message));

            return Results.Problem(
                title: "Publishing failed",
                detail: ex.Message,
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
