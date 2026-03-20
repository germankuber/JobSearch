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

    /// <summary>
    /// Generates a reply to a specific comment on a LinkedIn post.
    /// The reply should address both the original post context and the comment being replied to.
    /// </summary>
    /// <param name="postText">The text content of the original LinkedIn post</param>
    /// <param name="commentText">The text content of the comment being replied to</param>
    /// <param name="commentAuthor">The name of the comment author (optional)</param>
    /// <param name="instructions">Custom instructions for generating the reply</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Generated reply text</returns>
    Task<string> GenerateCommentReplyAsync(
        string postText,
        string commentText,
        string? commentAuthor,
        string instructions,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates thoughts/commentary for sharing a LinkedIn post.
    /// The generated text will appear as the user's thoughts when sharing the post.
    /// </summary>
    /// <param name="postText">The text content of the LinkedIn post being shared</param>
    /// <param name="instructions">Custom instructions for generating the share commentary</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Generated share commentary text</returns>
    Task<string> GenerateShareWithCommentAsync(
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
