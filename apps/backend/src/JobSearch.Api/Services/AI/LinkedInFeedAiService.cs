using JobSearch.Api.Interfaces;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;

namespace JobSearch.Api.Services.AI;

public class LinkedInFeedAiService(
    ApplicationDbContext dbContext,
    IStructuredLogger<LinkedInFeedAiService> logger) : ILinkedInFeedAiService
{
    private const string ModelId = "gpt-4.1";
    private const string ModuleName = "LinkedInFeedAi";

    public async Task<int> EvaluatePostRelevanceAsync(
        string postText,
        string instructions,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformationEvent(ModuleName, "EvaluateRelevance_Started",
            ("PostTextLength", postText?.Length ?? 0),
            ("InstructionsLength", instructions?.Length ?? 0));

        var kernel = await CreateKernelAsync(cancellationToken);

        var prompt = """
            You are an expert content evaluator. Your task is to assess how relevant a LinkedIn post is based on specific criteria.

            ## Evaluation Instructions
            {{$instructions}}

            ## LinkedIn Post Content
            {{$postText}}

            ## Your Task
            Evaluate how well this post matches the criteria in the instructions.

            ## CRITICAL: Output Format
            You MUST respond with ONLY a single integer between 0 and 100 representing the relevance percentage.
            - 0 = Completely irrelevant
            - 50 = Somewhat relevant
            - 100 = Perfectly relevant

            Examples of valid responses:
            - 75
            - 0
            - 100
            - 45

            DO NOT include any text, explanation, or formatting. ONLY output the number.
            """;

        var function = kernel.CreateFunctionFromPrompt(prompt);
        var result = await kernel.InvokeAsync(function, new KernelArguments
        {
            ["instructions"] = instructions,
            ["postText"] = postText
        }, cancellationToken);

        var resultText = result.GetValue<string>()?.Trim() ?? "0";

        if (!int.TryParse(resultText, out var percentage))
        {
            logger.LogWarningEvent(ModuleName, "EvaluateRelevance_ParseError",
                ("RawResult", resultText));
            percentage = 0;
        }

        percentage = Math.Clamp(percentage, 0, 100);

        logger.LogInformationEvent(ModuleName, "EvaluateRelevance_Completed",
            ("Percentage", percentage));

        return percentage;
    }

    public async Task<string> GenerateCommentAsync(
        string postText,
        string instructions,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformationEvent(ModuleName, "GenerateComment_Started",
            ("PostTextLength", postText?.Length ?? 0),
            ("InstructionsLength", instructions?.Length ?? 0));

        var kernel = await CreateKernelAsync(cancellationToken);

        var prompt = """
            You are an expert LinkedIn commenter. Your task is to generate an authentic, engaging comment for a LinkedIn post.

            ## Comment Instructions
            {{$instructions}}

            ## LinkedIn Post Content
            {{$postText}}

            ## Your Task
            Generate a comment that:
            1. Follows the specific instructions provided
            2. Is relevant to the post content
            3. Sounds natural and human (not AI-generated)
            4. Is professional and adds value to the conversation
            5. Is concise (typically 1-3 sentences unless instructions say otherwise)

            ## CRITICAL Rules
            - DO NOT use generic phrases like "Great post!" or "Thanks for sharing!"
            - DO NOT mention that you are an AI
            - DO reference something specific from the post content
            - DO match the tone of the original post (technical, casual, formal, etc.)

            Output ONLY the comment text, nothing else.
            """;

        var function = kernel.CreateFunctionFromPrompt(prompt);
        var result = await kernel.InvokeAsync(function, new KernelArguments
        {
            ["instructions"] = instructions,
            ["postText"] = postText
        }, cancellationToken);

        var comment = result.GetValue<string>()?.Trim() ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "GenerateComment_Completed",
            ("CommentLength", comment.Length));

        return comment;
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
