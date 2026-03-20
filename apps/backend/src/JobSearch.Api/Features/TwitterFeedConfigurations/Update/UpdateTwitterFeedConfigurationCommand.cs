using JobSearch.Api.Features.TwitterFeedConfigurations.Shared;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.Update;

public record UpdateTwitterFeedConfigurationCommand(
    Guid Id,
    string Name,
    string? Description,
    List<string> IncludeKeywords,
    List<string> ExcludeKeywords,
    bool LikeEnabled,
    ActionExecutionMode LikeMode,
    bool ReplyEnabled,
    ActionExecutionMode ReplyMode,
    bool ReplyOnBestResponse,
    bool RetweetEnabled,
    ActionExecutionMode RetweetMode,
    bool QuoteTweetEnabled,
    ActionExecutionMode QuoteTweetMode,
    int MaxLikesPerSession,
    int MaxRepliesPerSession,
    int MaxRetweetsPerSession,
    int MaxPostsToProcess,
    int MaxInteractionsPerAuthor,
    int AuthorInteractionWindowMinutes,
    string? CustomSearchUrl,
    List<string>? ReplyTemplates,
    List<string>? QuoteTweetTemplates,
    bool AiFilteringEnabled,
    string? AiFilteringInstructions,
    int AiFilteringThreshold,
    bool AiFilteringLikeEnabled,
    string? AiFilteringLikeInstructions,
    bool AiFilteringReplyEnabled,
    string? AiFilteringReplyInstructions,
    bool AiFilteringRetweetEnabled,
    string? AiFilteringRetweetInstructions,
    bool AiFilteringQuoteTweetEnabled,
    string? AiFilteringQuoteTweetInstructions,
    bool AiReplyEnabled,
    string? AiReplyInstructions,
    List<TwitterActionFilterDto>? ActionFilters) : IRequest<IResult>;
