using JobSearch.Api.Interfaces;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;

namespace JobSearch.Api.Services.AI;

public class LinkedInFeedAiService(
    ApplicationDbContext dbContext,
    IStructuredLogger<LinkedInFeedAiService> logger) : ILinkedInFeedAiService
{
    private const string FilteringModelId = "gpt-4o-mini";
    private const string CommentModelId = "gpt-4.1";
    private const string ModuleName = "LinkedInFeedAi";

    public async Task<int> EvaluatePostRelevanceAsync(
        string postText,
        string instructions,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformationEvent(ModuleName, "EvaluateRelevance_Started",
            ("PostTextLength", postText?.Length ?? 0),
            ("InstructionsLength", instructions?.Length ?? 0));

        var kernel = await CreateKernelAsync(FilteringModelId, cancellationToken);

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

    public async Task<MultiFilterResult> EvaluatePostMultiFilterAsync(
        string postText,
        MultiFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var hasAnyInstructions = !string.IsNullOrWhiteSpace(request.GeneralInstructions) ||
                                  !string.IsNullOrWhiteSpace(request.LikeInstructions) ||
                                  !string.IsNullOrWhiteSpace(request.CommentInstructions) ||
                                  !string.IsNullOrWhiteSpace(request.ShareInstructions) ||
                                  !string.IsNullOrWhiteSpace(request.ShareWithCommentInstructions);

        if (!hasAnyInstructions)
        {
            return new MultiFilterResult(null, null, null, null, null);
        }

        logger.LogInformationEvent(ModuleName, "MultiFilter_Started",
            ("PostTextLength", postText?.Length ?? 0),
            ("HasGeneral", !string.IsNullOrWhiteSpace(request.GeneralInstructions)),
            ("HasLike", !string.IsNullOrWhiteSpace(request.LikeInstructions)),
            ("HasComment", !string.IsNullOrWhiteSpace(request.CommentInstructions)),
            ("HasShare", !string.IsNullOrWhiteSpace(request.ShareInstructions)),
            ("HasShareWithComment", !string.IsNullOrWhiteSpace(request.ShareWithCommentInstructions)));

        var kernel = await CreateKernelAsync(FilteringModelId, cancellationToken);

        // Build the prompt with only the provided instructions
        var instructionSections = new List<string>();

        if (!string.IsNullOrWhiteSpace(request.GeneralInstructions))
            instructionSections.Add($"GENERAL: {request.GeneralInstructions}");

        if (!string.IsNullOrWhiteSpace(request.LikeInstructions))
            instructionSections.Add($"LIKE: {request.LikeInstructions}");

        if (!string.IsNullOrWhiteSpace(request.CommentInstructions))
            instructionSections.Add($"COMMENT: {request.CommentInstructions}");

        if (!string.IsNullOrWhiteSpace(request.ShareInstructions))
            instructionSections.Add($"SHARE: {request.ShareInstructions}");

        if (!string.IsNullOrWhiteSpace(request.ShareWithCommentInstructions))
            instructionSections.Add($"SHARE_WITH_COMMENT: {request.ShareWithCommentInstructions}");

        var instructionsText = string.Join("\n\n", instructionSections);

        var prompt = """
            You are an expert content evaluator. Your task is to assess how relevant a LinkedIn post is based on multiple criteria.

            ## LinkedIn Post Content
            {{$postText}}

            ## Evaluation Criteria
            Evaluate the post against EACH of the following criteria. Each criterion has a label (GENERAL, LIKE, COMMENT, SHARE, SHARE_WITH_COMMENT).

            {{$instructions}}

            ## Your Task
            For EACH criterion provided above, output a relevance score from 0 to 100.

            ## CRITICAL: Output Format
            You MUST respond with ONLY a JSON object containing the scores for each provided criterion.
            Use these exact keys: "general", "like", "comment", "share", "shareWithComment"
            Only include keys for criteria that were provided above.

            Example outputs:
            {"general": 75, "like": 80, "comment": 60}
            {"general": 50}
            {"like": 90, "comment": 45, "share": 30, "shareWithComment": 25}

            DO NOT include any text, explanation, or formatting outside the JSON. ONLY output the JSON object.
            """;

        var function = kernel.CreateFunctionFromPrompt(prompt);
        var result = await kernel.InvokeAsync(function, new KernelArguments
        {
            ["instructions"] = instructionsText,
            ["postText"] = postText
        }, cancellationToken);

        var resultText = result.GetValue<string>()?.Trim() ?? "{}";

        logger.LogInformationEvent(ModuleName, "MultiFilter_RawResult",
            ("RawResult", resultText.Length > 200 ? resultText[..200] : resultText));

        // Parse the JSON result
        int? generalScore = null, likeScore = null, commentScore = null, shareScore = null, shareWithCommentScore = null;

        try
        {
            var json = System.Text.Json.JsonDocument.Parse(resultText);
            var root = json.RootElement;

            if (root.TryGetProperty("general", out var gen) && gen.TryGetInt32(out var g))
                generalScore = Math.Clamp(g, 0, 100);

            if (root.TryGetProperty("like", out var lik) && lik.TryGetInt32(out var l))
                likeScore = Math.Clamp(l, 0, 100);

            if (root.TryGetProperty("comment", out var com) && com.TryGetInt32(out var c))
                commentScore = Math.Clamp(c, 0, 100);

            if (root.TryGetProperty("share", out var shr) && shr.TryGetInt32(out var s))
                shareScore = Math.Clamp(s, 0, 100);

            if (root.TryGetProperty("shareWithComment", out var swc) && swc.TryGetInt32(out var sw))
                shareWithCommentScore = Math.Clamp(sw, 0, 100);
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent(ModuleName, "MultiFilter_ParseError",
                ("RawResult", resultText),
                ("Error", ex.Message));
        }

        logger.LogInformationEvent(ModuleName, "MultiFilter_Completed",
            ("GeneralScore", generalScore?.ToString() ?? "null"),
            ("LikeScore", likeScore?.ToString() ?? "null"),
            ("CommentScore", commentScore?.ToString() ?? "null"),
            ("ShareScore", shareScore?.ToString() ?? "null"),
            ("ShareWithCommentScore", shareWithCommentScore?.ToString() ?? "null"));

        return new MultiFilterResult(generalScore, likeScore, commentScore, shareScore, shareWithCommentScore);
    }

    public async Task<string> GenerateCommentAsync(
        string postText,
        string instructions,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformationEvent(ModuleName, "GenerateComment_Started",
            ("PostTextLength", postText?.Length ?? 0),
            ("InstructionsLength", instructions?.Length ?? 0),
            ("Model", CommentModelId));

        try
        {
            var kernel = await CreateKernelAsync(CommentModelId, cancellationToken);

            var prompt = """
                            You are a real LinkedIn user commenting on posts in your feed.

                            ## Your voice
                            {{$instructions}}

                            ## The post
                            {{$postText}}

                            ## How to comment
                            Write exactly as a human would — imperfect, direct, specific.
                            Pick ONE of these approaches (vary based on the post):
                            - Share a short personal take or experience
                            - Respectfully push back or add nuance
                            - Ask a genuine question you actually want answered
                            - Highlight one specific detail that struck you

                            Avoid: generic openers, summarizing the post back, sounding like a LinkedIn influencer,
                            ending with hollow questions like "What do you think?", using em dashes.

                            Output only the comment. No quotes, no labels.
                        """;

            var function = kernel.CreateFunctionFromPrompt(prompt);
            var result = await kernel.InvokeAsync(function, new KernelArguments
            {
                ["instructions"] = instructions,
                ["postText"] = postText
            }, cancellationToken);

            var comment = result.GetValue<string>()?.Trim() ?? string.Empty;

            var commentPreview = comment.Length > 100 ? comment[..100] + "..." : comment;

            logger.LogInformationEvent(ModuleName, "GenerateComment_Completed",
                ("CommentLength", comment.Length),
                ("CommentPreview", commentPreview));

            return comment;
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, ModuleName, "GenerateComment_Failed",
                ("Error", ex.Message),
                ("Model", CommentModelId));
            throw;
        }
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
