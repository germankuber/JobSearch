using JobSearch.Api.Features.TwitterFeedConfigurations.Shared;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.Update;

public class UpdateTwitterFeedConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<UpdateTwitterFeedConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(UpdateTwitterFeedConfigurationCommand request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.CustomSearchUrl) &&
            !request.CustomSearchUrl.Contains("twitter", StringComparison.OrdinalIgnoreCase) &&
            !request.CustomSearchUrl.Contains("x.com", StringComparison.OrdinalIgnoreCase))
        {
            return Results.BadRequest("CustomSearchUrl must be a Twitter/X URL");
        }

        var configuration = await dbContext.Configurations
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (configuration == null)
            return Results.NotFound();

        var feedConfiguration = await dbContext.TwitterFeedConfigurations
            .Include(f => f.ActionFilters)
            .FirstOrDefaultAsync(f => f.ConfigurationId == request.Id, cancellationToken);

        if (feedConfiguration == null)
            return Results.NotFound();

        // Update configuration
        configuration.Name = request.Name;
        configuration.Description = request.Description;

        // Update feed configuration
        feedConfiguration.IncludeKeywords = request.IncludeKeywords ?? [];
        feedConfiguration.ExcludeKeywords = request.ExcludeKeywords ?? [];
        feedConfiguration.CustomSearchUrl = request.CustomSearchUrl;
        feedConfiguration.LikeEnabled = request.LikeEnabled;
        feedConfiguration.LikeMode = request.LikeMode;
        feedConfiguration.ReplyEnabled = request.ReplyEnabled;
        feedConfiguration.ReplyMode = request.ReplyMode;
        feedConfiguration.ReplyOnBestResponse = request.ReplyOnBestResponse;
        feedConfiguration.RetweetEnabled = request.RetweetEnabled;
        feedConfiguration.RetweetMode = request.RetweetMode;
        feedConfiguration.QuoteTweetEnabled = request.QuoteTweetEnabled;
        feedConfiguration.QuoteTweetMode = request.QuoteTweetMode;
        feedConfiguration.MaxLikesPerSession = request.MaxLikesPerSession;
        feedConfiguration.MaxRepliesPerSession = request.MaxRepliesPerSession;
        feedConfiguration.MaxRetweetsPerSession = request.MaxRetweetsPerSession;
        feedConfiguration.MaxPostsToProcess = request.MaxPostsToProcess;
        feedConfiguration.MaxInteractionsPerAuthor = request.MaxInteractionsPerAuthor;
        feedConfiguration.AuthorInteractionWindowMinutes = request.AuthorInteractionWindowMinutes;
        feedConfiguration.AiFilteringEnabled = request.AiFilteringEnabled;
        feedConfiguration.AiFilteringInstructions = request.AiFilteringInstructions;
        feedConfiguration.AiFilteringThreshold = request.AiFilteringThreshold;
        feedConfiguration.AiFilteringLikeEnabled = request.AiFilteringLikeEnabled;
        feedConfiguration.AiFilteringLikeInstructions = request.AiFilteringLikeInstructions;
        feedConfiguration.AiFilteringReplyEnabled = request.AiFilteringReplyEnabled;
        feedConfiguration.AiFilteringReplyInstructions = request.AiFilteringReplyInstructions;
        feedConfiguration.AiFilteringRetweetEnabled = request.AiFilteringRetweetEnabled;
        feedConfiguration.AiFilteringRetweetInstructions = request.AiFilteringRetweetInstructions;
        feedConfiguration.AiFilteringQuoteTweetEnabled = request.AiFilteringQuoteTweetEnabled;
        feedConfiguration.AiFilteringQuoteTweetInstructions = request.AiFilteringQuoteTweetInstructions;
        feedConfiguration.AiReplyEnabled = request.AiReplyEnabled;
        feedConfiguration.AiReplyInstructions = request.AiReplyInstructions;
        feedConfiguration.ReplyTemplates = request.ReplyTemplates ?? [];
        feedConfiguration.QuoteTweetTemplates = request.QuoteTweetTemplates ?? [];

        // Update action filters
        if (request.ActionFilters != null)
        {
            var existingFilters = feedConfiguration.ActionFilters.ToList();

            foreach (var filterDto in request.ActionFilters)
            {
                var existingFilter = existingFilters.FirstOrDefault(f =>
                    f.ActionType == filterDto.ActionType && f.FilterType == filterDto.FilterType);

                if (existingFilter != null)
                {
                    existingFilter.Enabled = filterDto.Enabled;
                    existingFilter.Instructions = filterDto.Instructions;
                    existingFilter.Threshold = filterDto.Threshold;
                    existingFilter.MinValue = filterDto.MinValue;
                }
                else
                {
                    feedConfiguration.ActionFilters.Add(new TwitterActionFilter
                    {
                        Id = Guid.NewGuid(),
                        TwitterFeedConfigurationId = feedConfiguration.Id,
                        ActionType = filterDto.ActionType,
                        FilterType = filterDto.FilterType,
                        Enabled = filterDto.Enabled,
                        Instructions = filterDto.Instructions,
                        Threshold = filterDto.Threshold,
                        MinValue = filterDto.MinValue
                    });
                }
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.NoContent();
    }
}
