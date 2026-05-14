namespace JobSearch.Api.Configuration;

public enum AiProviderType
{
    OpenAi,
    Ollama
}

public class AiProviderSettings
{
    public const string SectionName = "AiProvider";

    public AiProviderType Provider { get; set; } = AiProviderType.OpenAi;
    public OllamaSettings Ollama { get; set; } = new();
    public OpenAiSettings OpenAi { get; set; } = new();
}

public class OllamaSettings
{
    public string BaseUrl { get; set; } = "http://localhost:11434";
    public string Model { get; set; } = "qwen3.5:9b";
    public int TimeoutSeconds { get; set; } = 300;
    public double Temperature { get; set; } = 0.2;
}

public class OpenAiSettings
{
    public string Model { get; set; } = "gpt-4.1";
}
