namespace JobSearch.Api.Services.AI;

public interface ITwitterFeedAiService
{
    /// <summary>
    /// Evaluates the relevance of a tweet based on custom instructions.
    /// </summary>
    /// <param name="tweetText">The text content of the tweet</param>
    /// <param name="instructions">Custom instructions for evaluating relevance</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Relevance percentage (0-100)</returns>
    Task<int> EvaluateTweetRelevanceAsync(
        string tweetText,
        string instructions,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Evaluates tweet relevance for multiple action types in a single AI call.
    /// Returns scores for general filter and each action-specific filter.
    /// </summary>
    /// <param name="tweetText">The text content of the tweet</param>
    /// <param name="request">Request containing all filter instructions</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Scores for each filter type</returns>
    Task<TwitterMultiFilterResult> EvaluateTweetMultiFilterAsync(
        string tweetText,
        TwitterMultiFilterRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates a reply for a tweet based on custom instructions.
    /// </summary>
    /// <param name="tweetText">The text content of the tweet</param>
    /// <param name="instructions">Custom instructions for generating the reply</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Generated reply text</returns>
    Task<string> GenerateReplyAsync(
        string tweetText,
        string instructions,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates a reply to a specific reply on a tweet.
    /// The reply should address both the original tweet context and the reply being responded to.
    /// </summary>
    /// <param name="tweetText">The text content of the original tweet</param>
    /// <param name="replyText">The text content of the reply being responded to</param>
    /// <param name="replyAuthor">The username of the reply author (optional)</param>
    /// <param name="instructions">Custom instructions for generating the reply</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Generated reply text</returns>
    Task<string> GenerateReplyToReplyAsync(
        string tweetText,
        string replyText,
        string? replyAuthor,
        string instructions,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Request for Twitter multi-filter evaluation.
/// </summary>
public record TwitterMultiFilterRequest(
    string? GeneralInstructions,
    string? LikeInstructions,
    string? ReplyInstructions,
    string? RetweetInstructions,
    string? QuoteTweetInstructions);

/// <summary>
/// Result of Twitter multi-filter evaluation.
/// </summary>
public record TwitterMultiFilterResult(
    int? GeneralScore,
    int? LikeScore,
    int? ReplyScore,
    int? RetweetScore,
    int? QuoteTweetScore);
