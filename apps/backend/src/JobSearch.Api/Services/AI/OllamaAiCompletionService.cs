using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using JobSearch.Api.Configuration;
using JobSearch.Api.Interfaces;
using Microsoft.Extensions.Options;

namespace JobSearch.Api.Services.AI;

public class OllamaAiCompletionService(
    IHttpClientFactory httpClientFactory,
    IOptions<AiProviderSettings> settings,
    IStructuredLogger<OllamaAiCompletionService> logger) : IAiCompletionService
{
    private const string ModuleName = "OllamaCompletion";
    private const string HttpClientName = "Ollama";

    private readonly OllamaSettings _settings = settings.Value.Ollama;

    public string ProviderName => "Ollama";
    public string ModelName => _settings.Model;

    public async Task<string> CompleteAsync(string prompt, CancellationToken cancellationToken = default)
    {
        var client = httpClientFactory.CreateClient(HttpClientName);
        client.BaseAddress = new Uri(_settings.BaseUrl);
        client.Timeout = TimeSpan.FromSeconds(_settings.TimeoutSeconds);

        logger.LogInformationEvent(ModuleName, "Request_Started",
            ("Model", _settings.Model),
            ("PromptChars", prompt.Length));

        var request = new OllamaChatRequest(
            Model: _settings.Model,
            Messages: new[] { new OllamaMessage("user", prompt) },
            Stream: false,
            Options: new OllamaOptions(_settings.Temperature));

        HttpResponseMessage response;
        try
        {
            response = await client.PostAsJsonAsync("/api/chat", request, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, ModuleName, "Request_Failed",
                ("BaseUrl", _settings.BaseUrl),
                ("Model", _settings.Model));
            throw new InvalidOperationException(
                $"Failed to reach Ollama at {_settings.BaseUrl}. Is it running?", ex);
        }

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            logger.LogErrorEvent(ModuleName, "Request_NonSuccess",
                ("Status", (int)response.StatusCode),
                ("Body", body));
            throw new InvalidOperationException(
                $"Ollama returned {(int)response.StatusCode}: {body}");
        }

        var payload = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(cancellationToken: cancellationToken);
        var content = payload?.Message?.Content ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "Request_Completed",
            ("ResponseChars", content.Length));

        return content;
    }

    private sealed record OllamaChatRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("messages")] IReadOnlyList<OllamaMessage> Messages,
        [property: JsonPropertyName("stream")] bool Stream,
        [property: JsonPropertyName("options")] OllamaOptions Options);

    private sealed record OllamaMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string Content);

    private sealed record OllamaOptions(
        [property: JsonPropertyName("temperature")] double Temperature);

    private sealed class OllamaChatResponse
    {
        [JsonPropertyName("message")]
        public OllamaChatResponseMessage? Message { get; set; }
    }

    private sealed class OllamaChatResponseMessage
    {
        [JsonPropertyName("role")]
        public string? Role { get; set; }

        [JsonPropertyName("content")]
        public string? Content { get; set; }
    }
}
