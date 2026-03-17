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
