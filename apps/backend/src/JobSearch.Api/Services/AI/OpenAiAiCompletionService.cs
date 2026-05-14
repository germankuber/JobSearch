using JobSearch.Api.Configuration;
using JobSearch.Api.Interfaces;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace JobSearch.Api.Services.AI;

public class OpenAiAiCompletionService(
    ApplicationDbContext dbContext,
    IOptions<AiProviderSettings> settings,
    IStructuredLogger<OpenAiAiCompletionService> logger) : IAiCompletionService
{
    private const string ModuleName = "OpenAiCompletion";

    private readonly OpenAiSettings _settings = settings.Value.OpenAi;

    public string ProviderName => "OpenAi";
    public string ModelName => _settings.Model;

    public async Task<string> CompleteAsync(string prompt, CancellationToken cancellationToken = default)
    {
        var globalConfig = await dbContext.GlobalConfigurations
            .FirstOrDefaultAsync(cancellationToken);

        if (globalConfig?.OpenAiApiKey is null or { Length: 0 })
        {
            throw new InvalidOperationException(
                "OpenAI API key is not configured. Please configure it in Settings.");
        }

        logger.LogInformationEvent(ModuleName, "Request_Started",
            ("Model", _settings.Model),
            ("PromptChars", prompt.Length));

        var builder = Kernel.CreateBuilder();
        builder.AddOpenAIChatCompletion(_settings.Model, globalConfig.OpenAiApiKey);
        var kernel = builder.Build();

        var executionSettings = new OpenAIPromptExecutionSettings
        {
            MaxTokens = 8000,
            Temperature = 0.2
        };

        var function = kernel.CreateFunctionFromPrompt(prompt, executionSettings);
        var result = await kernel.InvokeAsync(function, cancellationToken: cancellationToken);

        var content = result.GetValue<string>() ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "Request_Completed",
            ("ResponseChars", content.Length));

        return content;
    }
}
