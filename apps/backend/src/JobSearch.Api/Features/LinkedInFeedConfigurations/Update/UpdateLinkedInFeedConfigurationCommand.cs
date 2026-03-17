using JobSearch.Api.Interfaces;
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
    bool ShareEnabled,
    ActionExecutionMode ShareMode,
    bool ShareWithCommentEnabled,
    ActionExecutionMode ShareWithCommentMode,
    int MaxLikesPerSession,
    int MaxCommentsPerSession,
    int MaxSharesPerSession,
    int MaxPostsToProcess,
    List<string> CommentTemplates,
    List<string> ShareWithCommentTemplates,
    bool AiFilteringEnabled,
    string? AiFilteringInstructions,
    int AiFilteringThreshold,
    bool AiCommentEnabled,
    string? AiCommentInstructions) : IRequest<IResult>;
