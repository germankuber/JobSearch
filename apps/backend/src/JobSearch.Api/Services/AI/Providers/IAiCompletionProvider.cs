namespace JobSearch.Api.Services.AI.Providers;

/// <summary>
/// Abstraction for AI completion providers (OpenAI, Ollama, etc.)
/// </summary>
public interface IAiCompletionProvider
{
    /// <summary>
    /// Gets a text completion from the AI model.
    /// </summary>
    /// <param name="prompt">The prompt to send to the model</param>
    /// <param name="options">Completion options (temperature, max tokens, etc.)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The generated text</returns>
    Task<string> GetCompletionAsync(
        string prompt,
        CompletionOptions options,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Options for AI completion requests.
/// </summary>
public record CompletionOptions
{
    /// <summary>
    /// The model to use for completion.
    /// </summary>
    public required string Model { get; init; }

    /// <summary>
    /// Temperature for controlling randomness (0 = deterministic, 1 = creative).
    /// </summary>
    public double Temperature { get; init; } = 0.7;

    /// <summary>
    /// Maximum number of tokens to generate.
    /// </summary>
    public int? MaxTokens { get; init; }
}
