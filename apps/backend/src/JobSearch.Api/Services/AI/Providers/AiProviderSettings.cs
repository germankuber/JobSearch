namespace JobSearch.Api.Services.AI.Providers;

/// <summary>
/// Configuration settings for AI providers.
/// </summary>
public class AiProviderSettings
{
    public const string SectionName = "AiProvider";

    /// <summary>
    /// The active provider type: "OpenAI" or "Ollama"
    /// </summary>
    public string Provider { get; set; } = "OpenAI";

    /// <summary>
    /// OpenAI-specific settings.
    /// </summary>
    public OpenAiSettings? OpenAI { get; set; }

    /// <summary>
    /// Ollama-specific settings.
    /// </summary>
    public OllamaSettings? Ollama { get; set; }
}

/// <summary>
/// OpenAI-specific configuration.
/// </summary>
public class OpenAiSettings
{
    /// <summary>
    /// Model to use for filtering/evaluation tasks.
    /// </summary>
    public string FilteringModel { get; set; } = "gpt-4o-mini";

    /// <summary>
    /// Model to use for content generation tasks.
    /// </summary>
    public string GenerationModel { get; set; } = "gpt-4.1";
}

/// <summary>
/// Ollama-specific configuration.
/// </summary>
public class OllamaSettings
{
    /// <summary>
    /// Base URL for the Ollama API.
    /// </summary>
    public string BaseUrl { get; set; } = "http://localhost:11434";

    /// <summary>
    /// Model to use for filtering/evaluation tasks.
    /// </summary>
    public string FilteringModel { get; set; } = "qwen3.5:9b";

    /// <summary>
    /// Model to use for content generation tasks.
    /// </summary>
    public string GenerationModel { get; set; } = "qwen3.5:9b";
}
