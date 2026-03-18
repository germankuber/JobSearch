using JobSearch.Api.Interfaces;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.Update;

public class UpdateLinkedInFeedConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<UpdateLinkedInFeedConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(UpdateLinkedInFeedConfigurationCommand request, CancellationToken cancellationToken)
    {
        var configuration = await dbContext.Configurations
            .Include(c => c.LinkedInFeedConfiguration)
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (configuration?.LinkedInFeedConfiguration == null)
        {
            return Results.NotFound();
        }

        // Validate CustomSearchUrl if provided
        if (!string.IsNullOrWhiteSpace(request.CustomSearchUrl) &&
            !request.CustomSearchUrl.Contains("linkedin", StringComparison.OrdinalIgnoreCase))
        {
            return Results.BadRequest("CustomSearchUrl must be a LinkedIn URL (must contain 'linkedin')");
        }

        configuration.Name = request.Name;
        configuration.Description = request.Description;

        var feedConfig = configuration.LinkedInFeedConfiguration;
        feedConfig.IncludeKeywords = request.IncludeKeywords ?? [];
        feedConfig.ExcludeKeywords = request.ExcludeKeywords ?? [];
        feedConfig.LikeEnabled = request.LikeEnabled;
        feedConfig.LikeMode = request.LikeMode;
        feedConfig.CommentEnabled = request.CommentEnabled;
        feedConfig.CommentMode = request.CommentMode;
        feedConfig.CommentOnBestResponse = request.CommentOnBestResponse;
        feedConfig.ShareEnabled = request.ShareEnabled;
        feedConfig.ShareMode = request.ShareMode;
        feedConfig.ShareWithCommentEnabled = request.ShareWithCommentEnabled;
        feedConfig.ShareWithCommentMode = request.ShareWithCommentMode;
        feedConfig.MaxLikesPerSession = request.MaxLikesPerSession;
        feedConfig.MaxCommentsPerSession = request.MaxCommentsPerSession;
        feedConfig.MaxSharesPerSession = request.MaxSharesPerSession;
        feedConfig.MaxPostsToProcess = request.MaxPostsToProcess;
        feedConfig.MaxInteractionsPerAuthor = request.MaxInteractionsPerAuthor;
        feedConfig.AuthorInteractionWindowMinutes = request.AuthorInteractionWindowMinutes;
        feedConfig.CustomSearchUrl = request.CustomSearchUrl;
        feedConfig.CommentTemplates = request.CommentTemplates ?? [];
        feedConfig.ShareWithCommentTemplates = request.ShareWithCommentTemplates ?? [];
        feedConfig.AiFilteringEnabled = request.AiFilteringEnabled;
        feedConfig.AiFilteringInstructions = request.AiFilteringInstructions;
        feedConfig.AiFilteringThreshold = request.AiFilteringThreshold;
        feedConfig.AiFilteringLikeEnabled = request.AiFilteringLikeEnabled;
        feedConfig.AiFilteringLikeInstructions = request.AiFilteringLikeInstructions;
        feedConfig.AiFilteringCommentEnabled = request.AiFilteringCommentEnabled;
        feedConfig.AiFilteringCommentInstructions = request.AiFilteringCommentInstructions;
        feedConfig.AiFilteringShareEnabled = request.AiFilteringShareEnabled;
        feedConfig.AiFilteringShareInstructions = request.AiFilteringShareInstructions;
        feedConfig.AiFilteringShareWithCommentEnabled = request.AiFilteringShareWithCommentEnabled;
        feedConfig.AiFilteringShareWithCommentInstructions = request.AiFilteringShareWithCommentInstructions;
        feedConfig.AiCommentEnabled = request.AiCommentEnabled;
        feedConfig.AiCommentInstructions = request.AiCommentInstructions;

        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new UpdateLinkedInFeedConfigurationResponse(
            configuration.Id,
            configuration.Name,
            configuration.Description,
            feedConfig.IncludeKeywords,
            feedConfig.ExcludeKeywords,
            feedConfig.LikeEnabled,
            feedConfig.LikeMode,
            feedConfig.CommentEnabled,
            feedConfig.CommentMode,
            feedConfig.CommentOnBestResponse,
            feedConfig.ShareEnabled,
            feedConfig.ShareMode,
            feedConfig.ShareWithCommentEnabled,
            feedConfig.ShareWithCommentMode,
            feedConfig.MaxLikesPerSession,
            feedConfig.MaxCommentsPerSession,
            feedConfig.MaxSharesPerSession,
            feedConfig.MaxPostsToProcess,
            feedConfig.MaxInteractionsPerAuthor,
            feedConfig.AuthorInteractionWindowMinutes,
            feedConfig.CustomSearchUrl,
            feedConfig.CommentTemplates,
            feedConfig.ShareWithCommentTemplates,
            feedConfig.AiFilteringEnabled,
            feedConfig.AiFilteringInstructions,
            feedConfig.AiFilteringThreshold,
            feedConfig.AiFilteringLikeEnabled,
            feedConfig.AiFilteringLikeInstructions,
            feedConfig.AiFilteringCommentEnabled,
            feedConfig.AiFilteringCommentInstructions,
            feedConfig.AiFilteringShareEnabled,
            feedConfig.AiFilteringShareInstructions,
            feedConfig.AiFilteringShareWithCommentEnabled,
            feedConfig.AiFilteringShareWithCommentInstructions,
            feedConfig.AiCommentEnabled,
            feedConfig.AiCommentInstructions,
            configuration.CreatedAt);

        return Results.Ok(response);
    }
}
