using JobSearch.Api.Interfaces;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;

namespace JobSearch.Api.Services.AI;

public class SemanticKernelTextProcessingService(
    ApplicationDbContext dbContext,
    IStructuredLogger<SemanticKernelTextProcessingService> logger) : ITextProcessingService
{
    private const string ModelId = "gpt-4.1";
    private const string ModuleName = "TextProcessing";

    public async Task<string> ExtractWritingPatternsAsync(
        string existingPatterns,
        string newContent,
        string description,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformationEvent(ModuleName, "ExtractingPatterns_Started",
            ("Description", description ?? "General"),
            ("NewContentLength", newContent?.Length ?? 0),
            ("HasExistingPatterns", !string.IsNullOrEmpty(existingPatterns)));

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

        var extractedPatterns = result.GetValue<string>() ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "ExtractingPatterns_Completed",
            ("Description", description ?? "General"),
            ("ResultLength", extractedPatterns.Length));

        return extractedPatterns;
    }

    public async Task<string> StandardizeTextAsync(
        string text,
        string? targetLanguage = null,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformationEvent(ModuleName, "StandardizeText_Started",
            ("TextLength", text?.Length ?? 0),
            ("TargetLanguage", targetLanguage ?? "same"));

        var kernel = await CreateKernelAsync(cancellationToken);

        var languageInstruction = string.IsNullOrWhiteSpace(targetLanguage)
            ? "1. Maintain the EXACT same language as the input (do not translate)"
            : $"1. Translate the text to {targetLanguage} while maintaining the meaning";

        var prompt = """
            You are a precise text editor. Your task is to standardize text by correcting errors and optionally translating.

            ## Input Text
            {{$text}}

            ## Your Task
            """ + languageInstruction + """

            2. Maintain the EXACT same writing style and tone
            3. Correct:
               - Spelling errors
               - Grammar mistakes
               - Syntax errors
               - Punctuation errors

            ## Important Rules
            - DO NOT rewrite or rephrase any content beyond what's needed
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

        var standardizedText = result.GetValue<string>() ?? text ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "StandardizeText_Completed",
            ("OriginalLength", text?.Length ?? 0),
            ("ResultLength", standardizedText.Length),
            ("TargetLanguage", targetLanguage ?? "same"));

        return standardizedText;
    }

    public async Task<string> RewriteTextAsync(
        string text,
        string patterns,
        string description,
        string targetLanguage,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformationEvent(ModuleName, "RewriteText_Started",
            ("TextLength", text?.Length ?? 0),
            ("TargetLanguage", targetLanguage),
            ("HasPatterns", !string.IsNullOrEmpty(patterns)));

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

        var rewrittenText = result.GetValue<string>() ?? text ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "RewriteText_Completed",
            ("OriginalLength", text?.Length ?? 0),
            ("ResultLength", rewrittenText.Length),
            ("TargetLanguage", targetLanguage));

        return rewrittenText;
    }

    public async Task<string> AnswerQuestionAsync(
        string question,
        string patterns,
        string description,
        string targetLanguage,
        string? jobDescription = null,
        string? resumeText = null,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformationEvent(ModuleName, "AnswerQuestion_Started",
            ("QuestionLength", question?.Length ?? 0),
            ("TargetLanguage", targetLanguage),
            ("HasPatterns", !string.IsNullOrEmpty(patterns)),
            ("HasJobDescription", !string.IsNullOrEmpty(jobDescription)),
            ("HasResumeText", !string.IsNullOrEmpty(resumeText)));

        var kernel = await CreateKernelAsync(cancellationToken);

        var jobContextSection = string.IsNullOrWhiteSpace(jobDescription)
            ? ""
            : """

            ## Job Context (Use this information to provide a relevant answer)
            {{$jobDescription}}
            """;

        var resumeContextSection = string.IsNullOrWhiteSpace(resumeText)
            ? ""
            : """

            ## Candidate Resume/CV (Use this information about the candidate to answer questions about their experience, skills, and background)
            {{$resumeText}}
            """;

        var prompt = """
            You are an expert writer who answers questions following specific writing patterns and styles.

            ## Configuration Purpose
            {{$description}}

            ## Writing Patterns to Follow
            {{$patterns}}
            """ + resumeContextSection + jobContextSection + """

            ## Question to Answer
            {{$question}}

            ## Target Language
            {{$targetLanguage}}

            ## Your Task
            1. Generate an answer to the question following ALL the writing patterns specified above
            2. The answer MUST be in {{$targetLanguage}}
            3. Apply the tone, style, and patterns from the configuration
            4. If resume/CV context is provided, use it to answer questions about the candidate's experience, skills, education, and background
            5. If job context is provided, use it to make the answer more relevant and specific to the job
            6. Make the answer sound natural and authentic to the specified style
            7. Be concise but complete

            Output only the answer, nothing else.
            """;

        var function = kernel.CreateFunctionFromPrompt(prompt);
        var result = await kernel.InvokeAsync(function, new KernelArguments
        {
            ["description"] = description ?? "General question answering",
            ["patterns"] = patterns ?? "No specific patterns. Use clear, professional writing.",
            ["question"] = question,
            ["targetLanguage"] = targetLanguage,
            ["jobDescription"] = jobDescription ?? "",
            ["resumeText"] = resumeText ?? ""
        }, cancellationToken);

        var answer = result.GetValue<string>() ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "AnswerQuestion_Completed",
            ("QuestionLength", question?.Length ?? 0),
            ("AnswerLength", answer.Length),
            ("TargetLanguage", targetLanguage),
            ("UsedJobDescription", !string.IsNullOrEmpty(jobDescription)),
            ("UsedResumeText", !string.IsNullOrEmpty(resumeText)));

        return answer;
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
