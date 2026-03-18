namespace JobSearch.Api.Services.AI;

public interface ILinkedInFeedAiService
{
    /// <summary>
    /// Evaluates the relevance of a post based on custom instructions.
    /// </summary>
    /// <param name="postText">The text content of the LinkedIn post</param>
    /// <param name="instructions">Custom instructions for evaluating relevance</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Relevance percentage (0-100)</returns>
    Task<int> EvaluatePostRelevanceAsync(
        string postText,
        string instructions,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Evaluates post relevance for multiple action types in a single AI call.
    /// Returns scores for general filter and each action-specific filter.
    /// </summary>
    /// <param name="postText">The text content of the LinkedIn post</param>
    /// <param name="request">Request containing all filter instructions</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Scores for each filter type</returns>
    Task<MultiFilterResult> EvaluatePostMultiFilterAsync(
        string postText,
        MultiFilterRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates a comment for a LinkedIn post based on custom instructions.
    /// </summary>
    /// <param name="postText">The text content of the LinkedIn post</param>
    /// <param name="instructions">Custom instructions for generating the comment</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Generated comment text</returns>
    Task<string> GenerateCommentAsync(
        string postText,
        string instructions,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Request for multi-filter evaluation.
/// </summary>
public record MultiFilterRequest(
    string? GeneralInstructions,
    string? LikeInstructions,
    string? CommentInstructions,
    string? ShareInstructions,
    string? ShareWithCommentInstructions);

/// <summary>
/// Result of multi-filter evaluation.
/// </summary>
public record MultiFilterResult(
    int? GeneralScore,
    int? LikeScore,
    int? CommentScore,
    int? ShareScore,
    int? ShareWithCommentScore);
