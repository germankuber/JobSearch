using JobSearch.Api.Features.LinkedInFeedConfigurations.Shared;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.GetById;

public class GetLinkedInFeedConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetLinkedInFeedConfigurationQuery, IResult>
{
    public async Task<IResult> OnHandle(GetLinkedInFeedConfigurationQuery request, CancellationToken cancellationToken)
    {
        var configuration = await dbContext.Configurations
            .Include(c => c.LinkedInFeedConfiguration)
                .ThenInclude(lfc => lfc!.ActionFilters)
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (configuration?.LinkedInFeedConfiguration == null)
        {
            return Results.NotFound();
        }

        var feedConfig = configuration.LinkedInFeedConfiguration;

        var actionFilterDtos = feedConfig.ActionFilters
            .Select(f => new ActionFilterDto(
                f.Id,
                f.ActionType,
                f.FilterType,
                f.Enabled,
                f.Instructions,
                f.Threshold,
                f.MinValue))
            .ToList();

        var response = new GetLinkedInFeedConfigurationResponse(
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
            feedConfig.AiShareWithCommentEnabled,
            feedConfig.AiShareWithCommentInstructions,
            actionFilterDtos,
            configuration.CreatedAt);

        return Results.Ok(response);
    }
}
