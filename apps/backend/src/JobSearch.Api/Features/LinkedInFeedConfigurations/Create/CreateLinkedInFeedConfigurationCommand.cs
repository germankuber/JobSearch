using JobSearch.Api.Interfaces;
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
    bool ShareEnabled,
    ActionExecutionMode ShareMode,
    bool ShareWithCommentEnabled,
    ActionExecutionMode ShareWithCommentMode,
    int MaxLikesPerSession = 10,
    int MaxCommentsPerSession = 5,
    int MaxSharesPerSession = 3,
    int MaxPostsToProcess = 100,
    List<string>? CommentTemplates = null,
    List<string>? ShareWithCommentTemplates = null,
    bool AiFilteringEnabled = false,
    string? AiFilteringInstructions = null,
    int AiFilteringThreshold = 70,
    bool AiCommentEnabled = false,
    string? AiCommentInstructions = null) : IRequest<IResult>;
