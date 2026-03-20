using JobSearch.Api.Features.LinkedInFeedConfigurations.Shared;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.Create;

public record CreateLinkedInFeedConfigurationCommand(
    string Name,
    string? Description,
    List<string> IncludeKeywords,
    List<string> ExcludeKeywords,
    bool LikeEnabled,
    ActionExecutionMode LikeMode,
    bool CommentEnabled,
    ActionExecutionMode CommentMode,
    bool CommentOnBestResponse,
    bool ShareEnabled,
    ActionExecutionMode ShareMode,
    bool ShareWithCommentEnabled,
    ActionExecutionMode ShareWithCommentMode,
    int MaxLikesPerSession = 10,
    int MaxCommentsPerSession = 5,
    int MaxSharesPerSession = 3,
    int MaxPostsToProcess = 100,
    int MaxInteractionsPerAuthor = 3,
    int AuthorInteractionWindowMinutes = 10,
    string? CustomSearchUrl = null,
    List<string>? CommentTemplates = null,
    List<string>? ShareWithCommentTemplates = null,
    // General AI Filtering
    bool AiFilteringEnabled = false,
    string? AiFilteringInstructions = null,
    int AiFilteringThreshold = 70,
    // Per-action AI Filtering
    bool AiFilteringLikeEnabled = false,
    string? AiFilteringLikeInstructions = null,
    bool AiFilteringCommentEnabled = false,
    string? AiFilteringCommentInstructions = null,
    bool AiFilteringShareEnabled = false,
    string? AiFilteringShareInstructions = null,
    bool AiFilteringShareWithCommentEnabled = false,
    string? AiFilteringShareWithCommentInstructions = null,
    // AI Comment generation
    bool AiCommentEnabled = false,
    string? AiCommentInstructions = null,
    // AI Share with Comment generation
    bool AiShareWithCommentEnabled = false,
    string? AiShareWithCommentInstructions = null,
    // New action filters
    List<ActionFilterDto>? ActionFilters = null) : IRequest<IResult>;
