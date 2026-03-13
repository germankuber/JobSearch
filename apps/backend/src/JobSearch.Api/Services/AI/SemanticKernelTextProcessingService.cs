using JobSearch.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;

namespace JobSearch.Api.Services.AI;

public class SemanticKernelTextProcessingService(
    ApplicationDbContext dbContext,
    ILogger<SemanticKernelTextProcessingService> logger) : ITextProcessingService
{
    private const string ModelId = "gpt-4.1";

    public async Task<string> ExtractWritingPatternsAsync(
        string existingPatterns,
        string newContent,
        string description,
        CancellationToken cancellationToken = default)
    {
        var kernel = await CreateKernelAsync(cancellationToken);

        var prompt = """
            You are an expert writing analyst. Your task is to extract and consolidate writing patterns from text samples.

            ## Context
            This configuration will be used for: {{$description}}

            ## Existing Patterns (if any)
            {{$existingPatterns}}

            ## New Content to Analyze
            {{$newContent}}

            ## Your Task
            1. Analyze the new content and extract:
               - Writing tone (formal, casual, professional, friendly, etc.)
               - Sentence structure patterns
               - Common phrases and expressions
               - Vocabulary preferences
               - Punctuation habits
               - Paragraph organization style
               - Any unique stylistic elements

            2. If there are existing patterns:
               - Merge the new patterns with existing ones
               - Remove duplicates and redundant information
               - Consolidate similar patterns
               - Keep only the most useful and distinctive patterns

            3. Output a clean, organized list of patterns that can be used as a reference for text generation.

            ## Important
            - Be concise but comprehensive
            - Remove any content that is not about writing patterns
            - Focus on actionable guidance for text generation
            - If new patterns contradict existing ones, prefer the more recent/refined version

            Output only the consolidated patterns, no explanations or metadata.
            """;

        var function = kernel.CreateFunctionFromPrompt(prompt);
        var result = await kernel.InvokeAsync(function, new KernelArguments
        {
            ["description"] = description ?? "General text rewriting",
            ["existingPatterns"] = existingPatterns ?? "No existing patterns yet.",
            ["newContent"] = newContent
        }, cancellationToken);

        return result.GetValue<string>() ?? string.Empty;
    }

    public async Task<string> StandardizeTextAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        var kernel = await CreateKernelAsync(cancellationToken);

        var prompt = """
            You are a precise text editor. Your task is to standardize text by correcting only errors.

            ## Input Text
            {{$text}}

            ## Your Task
            1. Maintain the EXACT same language as the input (do not translate)
            2. Maintain the EXACT same writing style and tone
            3. ONLY correct:
               - Spelling errors
               - Grammar mistakes
               - Syntax errors
               - Punctuation errors

            ## Important Rules
            - DO NOT rewrite or rephrase any content
            - DO NOT change the vocabulary or word choices
            - DO NOT add or remove information
            - DO NOT change the structure or organization
            - ONLY fix clear errors, not stylistic choices

            Output only the corrected text, nothing else.
            """;

        var function = kernel.CreateFunctionFromPrompt(prompt);
        var result = await kernel.InvokeAsync(function, new KernelArguments
        {
            ["text"] = text
        }, cancellationToken);

        return result.GetValue<string>() ?? text;
    }

    public async Task<string> RewriteTextAsync(
        string text,
        string patterns,
        string description,
        string targetLanguage,
        CancellationToken cancellationToken = default)
    {
        var kernel = await CreateKernelAsync(cancellationToken);

        var prompt = """
            You are an expert writer who adapts text to match specific writing patterns and styles.

            ## Configuration Purpose
            {{$description}}

            ## Writing Patterns to Follow
            {{$patterns}}

            ## Text to Rewrite
            {{$text}}

            ## Target Language
            {{$targetLanguage}}

            ## Your Task
            1. Rewrite the provided text following ALL the writing patterns specified above
            2. The output MUST be in {{$targetLanguage}}
            3. Maintain the same meaning and information
            4. Apply the tone, style, and patterns from the configuration
            5. Make it sound natural and authentic to the specified style

            Output only the rewritten text, nothing else.
            """;

        var function = kernel.CreateFunctionFromPrompt(prompt);
        var result = await kernel.InvokeAsync(function, new KernelArguments
        {
            ["description"] = description ?? "General rewriting",
            ["patterns"] = patterns ?? "No specific patterns. Use clear, professional writing.",
            ["text"] = text,
            ["targetLanguage"] = targetLanguage
        }, cancellationToken);

        return result.GetValue<string>() ?? text;
    }

    public async Task<string> AnswerQuestionAsync(
        string question,
        string patterns,
        string description,
        string targetLanguage,
        CancellationToken cancellationToken = default)
    {
        var kernel = await CreateKernelAsync(cancellationToken);

        var prompt = """
            You are an expert writer who answers questions following specific writing patterns and styles.

            ## Configuration Purpose
            {{$description}}

            ## Writing Patterns to Follow
            {{$patterns}}

            ## Question to Answer
            {{$question}}

            ## Target Language
            {{$targetLanguage}}

            ## Your Task
            1. Generate an answer to the question following ALL the writing patterns specified above
            2. The answer MUST be in {{$targetLanguage}}
            3. Apply the tone, style, and patterns from the configuration
            4. Make the answer sound natural and authentic to the specified style
            5. Be concise but complete

            Output only the answer, nothing else.
            """;

        var function = kernel.CreateFunctionFromPrompt(prompt);
        var result = await kernel.InvokeAsync(function, new KernelArguments
        {
            ["description"] = description ?? "General question answering",
            ["patterns"] = patterns ?? "No specific patterns. Use clear, professional writing.",
            ["question"] = question,
            ["targetLanguage"] = targetLanguage
        }, cancellationToken);

        return result.GetValue<string>() ?? string.Empty;
    }

    private async Task<Kernel> CreateKernelAsync(CancellationToken cancellationToken)
    {
        var globalConfig = await dbContext.GlobalConfigurations
            .FirstOrDefaultAsync(cancellationToken);

        if (globalConfig?.OpenAiApiKey is null or { Length: 0 })
        {
            throw new InvalidOperationException(
                "OpenAI API key is not configured. Please configure it in Settings.");
        }

        var builder = Kernel.CreateBuilder();
        builder.AddOpenAIChatCompletion(ModelId, globalConfig.OpenAiApiKey);

        return builder.Build();
    }
}
