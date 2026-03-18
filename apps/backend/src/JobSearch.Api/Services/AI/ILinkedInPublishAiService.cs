namespace JobSearch.Api.Services.AI;

public interface ILinkedInPublishAiService
{
    /// <summary>
    /// Generates content for a LinkedIn publication based on a URL and instructions.
    /// </summary>
    /// <param name="url">The URL to create content about</param>
    /// <param name="instructions">Instructions for generating the content</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Generated publication content</returns>
    Task<string> GeneratePublishContentAsync(
        string url,
        string instructions,
        CancellationToken cancellationToken = default);
}
