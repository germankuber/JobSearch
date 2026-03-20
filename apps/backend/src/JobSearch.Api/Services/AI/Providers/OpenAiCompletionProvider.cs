using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;

namespace JobSearch.Api.Services.AI.Providers;

/// <summary>
/// OpenAI implementation of the AI completion provider using Semantic Kernel.
/// </summary>
public class OpenAiCompletionProvider(
    ApplicationDbContext dbContext,
    IStructuredLogger<OpenAiCompletionProvider> logger) : IAiCompletionProvider
{
    private const string ModuleName = "OpenAiProvider";

    public async Task<string> GetCompletionAsync(
        string prompt,
        CompletionOptions options,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformationEvent(ModuleName, "Completion_Started",
            ("Provider", "OpenAI"),
            ("Model", options.Model),
            ("Temperature", options.Temperature),
            ("MaxTokens", options.MaxTokens ?? 2048),
            ("PromptLength", prompt.Length));

        var kernel = await CreateKernelAsync(options.Model, cancellationToken);

        var executionSettings = new PromptExecutionSettings
        {
            ExtensionData = new Dictionary<string, object>
            {
                ["temperature"] = options.Temperature,
                ["max_tokens"] = options.MaxTokens ?? 2048
            }
        };

        var function = kernel.CreateFunctionFromPrompt(prompt);
        var result = await kernel.InvokeAsync(function, new KernelArguments(executionSettings), cancellationToken);

        var response = result.GetValue<string>()?.Trim() ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "Completion_Completed",
            ("Provider", "OpenAI"),
            ("Model", options.Model),
            ("ResponseLength", response.Length),
            ("ResponsePreview", response.Length > 200 ? response[..200] : response));

        return response;
    }

    private async Task<Kernel> CreateKernelAsync(string modelId, CancellationToken cancellationToken)
    {
        var globalConfig = await dbContext.GlobalConfigurations
            .FirstOrDefaultAsync(cancellationToken);

        if (globalConfig?.OpenAiApiKey is null or { Length: 0 })
        {
            throw new InvalidOperationException(
                "OpenAI API key is not configured. Please configure it in Settings.");
        }

        var builder = Kernel.CreateBuilder();
        builder.AddOpenAIChatCompletion(modelId, globalConfig.OpenAiApiKey);

        return builder.Build();
    }
}
