using JobSearch.Api.Features.TwitterFeedConfigurations.Shared;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.GetById;

public class GetTwitterFeedConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetTwitterFeedConfigurationQuery, IResult>
{
    public async Task<IResult> OnHandle(GetTwitterFeedConfigurationQuery request, CancellationToken cancellationToken)
    {
        var configuration = await dbContext.Configurations
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (configuration == null)
            return Results.NotFound();

        var feedConfiguration = await dbContext.TwitterFeedConfigurations
            .Include(f => f.ActionFilters)
            .FirstOrDefaultAsync(f => f.ConfigurationId == request.Id, cancellationToken);

        if (feedConfiguration == null)
            return Results.NotFound();

        var actionFilterDtos = feedConfiguration.ActionFilters
            .Select(f => new TwitterActionFilterDto(
                f.Id,
                f.ActionType,
                f.FilterType,
                f.Enabled,
                f.Instructions,
                f.Threshold,
                f.MinValue))
            .ToList();

        var response = new GetTwitterFeedConfigurationResponse(
            configuration.Id,
            configuration.Name,
            configuration.Description,
            feedConfiguration.IncludeKeywords,
            feedConfiguration.ExcludeKeywords,
            feedConfiguration.LikeEnabled,
            feedConfiguration.LikeMode,
            feedConfiguration.ReplyEnabled,
            feedConfiguration.ReplyMode,
            feedConfiguration.ReplyOnBestResponse,
            feedConfiguration.RetweetEnabled,
            feedConfiguration.RetweetMode,
            feedConfiguration.QuoteTweetEnabled,
            feedConfiguration.QuoteTweetMode,
            feedConfiguration.MaxLikesPerSession,
            feedConfiguration.MaxRepliesPerSession,
            feedConfiguration.MaxRetweetsPerSession,
            feedConfiguration.MaxPostsToProcess,
            feedConfiguration.MaxInteractionsPerAuthor,
            feedConfiguration.AuthorInteractionWindowMinutes,
            feedConfiguration.CustomSearchUrl,
            feedConfiguration.ReplyTemplates,
            feedConfiguration.QuoteTweetTemplates,
            feedConfiguration.AiFilteringEnabled,
            feedConfiguration.AiFilteringInstructions,
            feedConfiguration.AiFilteringThreshold,
            feedConfiguration.AiFilteringLikeEnabled,
            feedConfiguration.AiFilteringLikeInstructions,
            feedConfiguration.AiFilteringReplyEnabled,
            feedConfiguration.AiFilteringReplyInstructions,
            feedConfiguration.AiFilteringRetweetEnabled,
            feedConfiguration.AiFilteringRetweetInstructions,
            feedConfiguration.AiFilteringQuoteTweetEnabled,
            feedConfiguration.AiFilteringQuoteTweetInstructions,
            feedConfiguration.AiReplyEnabled,
            feedConfiguration.AiReplyInstructions,
            actionFilterDtos,
            configuration.CreatedAt);

        return Results.Ok(response);
    }
}
