using JobSearch.Api.Features.TwitterFeedConfigurations.Shared;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.Create;

public record CreateTwitterFeedConfigurationCommand(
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
    int MaxLikesPerSession = 10,
    int MaxRepliesPerSession = 5,
    int MaxRetweetsPerSession = 3,
    int MaxPostsToProcess = 100,
    int MaxInteractionsPerAuthor = 3,
    int AuthorInteractionWindowMinutes = 10,
    string? CustomSearchUrl = null,
    List<string>? ReplyTemplates = null,
    List<string>? QuoteTweetTemplates = null,
    bool AiFilteringEnabled = false,
    string? AiFilteringInstructions = null,
    int AiFilteringThreshold = 70,
    bool AiFilteringLikeEnabled = false,
    string? AiFilteringLikeInstructions = null,
    bool AiFilteringReplyEnabled = false,
    string? AiFilteringReplyInstructions = null,
    bool AiFilteringRetweetEnabled = false,
    string? AiFilteringRetweetInstructions = null,
    bool AiFilteringQuoteTweetEnabled = false,
    string? AiFilteringQuoteTweetInstructions = null,
    bool AiReplyEnabled = false,
    string? AiReplyInstructions = null,
    List<TwitterActionFilterDto>? ActionFilters = null) : IRequest<IResult>;
