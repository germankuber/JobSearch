using JobSearch.Api.Features.TwitterFeedConfigurations.Shared;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using ConfigurationEntity = JobSearch.Data.Models.Configuration;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.Create;

public class CreateTwitterFeedConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<CreateTwitterFeedConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(CreateTwitterFeedConfigurationCommand request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.CustomSearchUrl) &&
            !request.CustomSearchUrl.Contains("twitter", StringComparison.OrdinalIgnoreCase) &&
            !request.CustomSearchUrl.Contains("x.com", StringComparison.OrdinalIgnoreCase))
        {
            return Results.BadRequest("CustomSearchUrl must be a Twitter/X URL");
        }

        var configuration = new ConfigurationEntity
        {
            Id = Guid.NewGuid(),
            ProviderId = ProviderIds.TwitterFeed,
            Name = request.Name,
            Description = request.Description,
            CreatedAt = DateTime.UtcNow
        };

        var feedConfiguration = new TwitterFeedConfiguration
        {
            Id = Guid.NewGuid(),
            ConfigurationId = configuration.Id,
            IncludeKeywords = request.IncludeKeywords ?? [],
            ExcludeKeywords = request.ExcludeKeywords ?? [],
            CustomSearchUrl = request.CustomSearchUrl,
            LikeEnabled = request.LikeEnabled,
            LikeMode = request.LikeMode,
            ReplyEnabled = request.ReplyEnabled,
            ReplyMode = request.ReplyMode,
            ReplyOnBestResponse = request.ReplyOnBestResponse,
            RetweetEnabled = request.RetweetEnabled,
            RetweetMode = request.RetweetMode,
            QuoteTweetEnabled = request.QuoteTweetEnabled,
            QuoteTweetMode = request.QuoteTweetMode,
            MaxLikesPerSession = request.MaxLikesPerSession,
            MaxRepliesPerSession = request.MaxRepliesPerSession,
            MaxRetweetsPerSession = request.MaxRetweetsPerSession,
            MaxPostsToProcess = request.MaxPostsToProcess,
            MaxInteractionsPerAuthor = request.MaxInteractionsPerAuthor,
            AuthorInteractionWindowMinutes = request.AuthorInteractionWindowMinutes,
            AiFilteringEnabled = request.AiFilteringEnabled,
            AiFilteringInstructions = request.AiFilteringInstructions,
            AiFilteringThreshold = request.AiFilteringThreshold,
            AiFilteringLikeEnabled = request.AiFilteringLikeEnabled,
            AiFilteringLikeInstructions = request.AiFilteringLikeInstructions,
            AiFilteringReplyEnabled = request.AiFilteringReplyEnabled,
            AiFilteringReplyInstructions = request.AiFilteringReplyInstructions,
            AiFilteringRetweetEnabled = request.AiFilteringRetweetEnabled,
            AiFilteringRetweetInstructions = request.AiFilteringRetweetInstructions,
            AiFilteringQuoteTweetEnabled = request.AiFilteringQuoteTweetEnabled,
            AiFilteringQuoteTweetInstructions = request.AiFilteringQuoteTweetInstructions,
            AiReplyEnabled = request.AiReplyEnabled,
            AiReplyInstructions = request.AiReplyInstructions,
            ReplyTemplates = request.ReplyTemplates ?? [],
            QuoteTweetTemplates = request.QuoteTweetTemplates ?? []
        };

        if (request.ActionFilters != null)
        {
            foreach (var filterDto in request.ActionFilters)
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

        dbContext.Configurations.Add(configuration);
        dbContext.TwitterFeedConfigurations.Add(feedConfiguration);
        await dbContext.SaveChangesAsync(cancellationToken);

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

        var response = new CreateTwitterFeedConfigurationResponse(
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

        return Results.Created($"/api/configurations/twitter-feed/{configuration.Id}", response);
    }
}
