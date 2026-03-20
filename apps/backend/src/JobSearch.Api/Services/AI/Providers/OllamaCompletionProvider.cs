using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using JobSearch.Infrastructure.Logging;
using Microsoft.Extensions.Options;

namespace JobSearch.Api.Services.AI.Providers;

/// <summary>
/// Ollama implementation of the AI completion provider using HTTP API.
/// </summary>
public class OllamaCompletionProvider(
    HttpClient httpClient,
    IOptions<AiProviderSettings> settings,
    IStructuredLogger<OllamaCompletionProvider> logger) : IAiCompletionProvider
{
    private const string ModuleName = "OllamaProvider";

    public async Task<string> GetCompletionAsync(
        string prompt,
        CompletionOptions options,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = settings.Value.Ollama?.BaseUrl ?? "http://localhost:11434";

        logger.LogInformationEvent(ModuleName, "Completion_Started",
            ("Provider", "Ollama"),
            ("Model", options.Model),
            ("BaseUrl", baseUrl),
            ("Temperature", options.Temperature),
            ("MaxTokens", options.MaxTokens ?? 2048),
            ("PromptLength", prompt.Length));

        var request = new OllamaGenerateRequest
        {
            Model = options.Model,
            Prompt = prompt,
            Stream = false,
            Think = false, // Disable thinking mode for direct responses
            Options = new OllamaOptions
            {
                Temperature = options.Temperature,
                NumPredict = options.MaxTokens
            }
        };

        var response = await httpClient.PostAsJsonAsync(
            $"{baseUrl}/api/generate",
            request,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        // Read raw JSON first for debugging
        var rawJson = await response.Content.ReadAsStringAsync(cancellationToken);
        logger.LogInformationEvent(ModuleName, "RawResponse",
            ("RawJson", rawJson.Length > 500 ? rawJson[..500] : rawJson));

        var result = JsonSerializer.Deserialize<OllamaGenerateResponse>(rawJson);
        var responseText = result?.Response?.Trim() ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "Completion_Completed",
            ("Provider", "Ollama"),
            ("Model", options.Model),
            ("ResponseLength", responseText.Length),
            ("ResponsePreview", responseText.Length > 200 ? responseText[..200] : responseText),
            ("TotalDuration", result?.TotalDuration),
            ("EvalCount", result?.EvalCount));

        return responseText;
    }
}

#region Ollama DTOs

internal class OllamaGenerateRequest
{
    [JsonPropertyName("model")]
    public required string Model { get; set; }

    [JsonPropertyName("prompt")]
    public required string Prompt { get; set; }

    [JsonPropertyName("stream")]
    public bool Stream { get; set; }

    [JsonPropertyName("think")]
    public bool? Think { get; set; }

    [JsonPropertyName("options")]
    public OllamaOptions? Options { get; set; }
}

internal class OllamaOptions
{
    [JsonPropertyName("temperature")]
    public double? Temperature { get; set; }

    [JsonPropertyName("num_predict")]
    public int? NumPredict { get; set; }
}

internal class OllamaGenerateResponse
{
    [JsonPropertyName("model")]
    public string? Model { get; set; }

    [JsonPropertyName("response")]
    public string? Response { get; set; }

    [JsonPropertyName("thinking")]
    public string? Thinking { get; set; }

    [JsonPropertyName("done")]
    public bool Done { get; set; }

    [JsonPropertyName("total_duration")]
    public long? TotalDuration { get; set; }

    [JsonPropertyName("eval_count")]
    public int? EvalCount { get; set; }
}

#endregion
