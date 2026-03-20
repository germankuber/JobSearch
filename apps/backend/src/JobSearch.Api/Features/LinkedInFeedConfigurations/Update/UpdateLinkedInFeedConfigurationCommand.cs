using JobSearch.Api.Features.LinkedInFeedConfigurations.Shared;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.Update;

public record UpdateLinkedInFeedConfigurationCommand(
    Guid Id,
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
    int MaxLikesPerSession,
    int MaxCommentsPerSession,
    int MaxSharesPerSession,
    int MaxPostsToProcess,
    int MaxInteractionsPerAuthor,
    int AuthorInteractionWindowMinutes,
    string? CustomSearchUrl,
    List<string> CommentTemplates,
    List<string> ShareWithCommentTemplates,
    // General AI Filtering (legacy - kept for backward compatibility)
    bool AiFilteringEnabled,
    string? AiFilteringInstructions,
    int AiFilteringThreshold,
    // Per-action AI Filtering (legacy - kept for backward compatibility)
    bool AiFilteringLikeEnabled,
    string? AiFilteringLikeInstructions,
    bool AiFilteringCommentEnabled,
    string? AiFilteringCommentInstructions,
    bool AiFilteringShareEnabled,
    string? AiFilteringShareInstructions,
    bool AiFilteringShareWithCommentEnabled,
    string? AiFilteringShareWithCommentInstructions,
    // AI Comment generation
    bool AiCommentEnabled,
    string? AiCommentInstructions,
    // AI Share with Comment generation
    bool AiShareWithCommentEnabled,
    string? AiShareWithCommentInstructions,
    // New action filters
    List<ActionFilterDto>? ActionFilters) : IRequest<IResult>;
