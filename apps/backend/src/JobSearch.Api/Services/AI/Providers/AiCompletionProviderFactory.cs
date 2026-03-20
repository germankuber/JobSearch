using Microsoft.Extensions.Options;

namespace JobSearch.Api.Services.AI.Providers;

/// <summary>
/// Factory for creating AI completion providers based on configuration.
/// </summary>
public interface IAiCompletionProviderFactory
{
    /// <summary>
    /// Gets the configured AI completion provider.
    /// </summary>
    IAiCompletionProvider GetProvider();

    /// <summary>
    /// Gets the model ID to use for filtering tasks.
    /// </summary>
    string GetFilteringModel();

    /// <summary>
    /// Gets the model ID to use for generation tasks.
    /// </summary>
    string GetGenerationModel();
}

public class AiCompletionProviderFactory(
    IServiceProvider serviceProvider,
    IOptions<AiProviderSettings> settings) : IAiCompletionProviderFactory
{
    public IAiCompletionProvider GetProvider()
    {
        return settings.Value.Provider.ToLowerInvariant() switch
        {
            "ollama" => serviceProvider.GetRequiredService<OllamaCompletionProvider>(),
            "openai" => serviceProvider.GetRequiredService<OpenAiCompletionProvider>(),
            _ => serviceProvider.GetRequiredService<OpenAiCompletionProvider>()
        };
    }

    public string GetFilteringModel()
    {
        var config = settings.Value;
        return config.Provider.ToLowerInvariant() switch
        {
            "ollama" => config.Ollama?.FilteringModel ?? "qwen3.5:9b",
            "openai" => config.OpenAI?.FilteringModel ?? "gpt-4o-mini",
            _ => config.OpenAI?.FilteringModel ?? "gpt-4o-mini"
        };
    }

    public string GetGenerationModel()
    {
        var config = settings.Value;
        return config.Provider.ToLowerInvariant() switch
        {
            "ollama" => config.Ollama?.GenerationModel ?? "qwen3.5:9b",
            "openai" => config.OpenAI?.GenerationModel ?? "gpt-4.1",
            _ => config.OpenAI?.GenerationModel ?? "gpt-4.1"
        };
    }
}
