using JobSearch.Api.Extensions;
using JobSearch.Api.Interfaces;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.OpenAI;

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
        // Sanitize input text to prevent JSON serialization issues
        var sanitizedPostText = postText.SanitizeForAi() ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "EvaluateRelevance_Started",
            ("PostTextLength", sanitizedPostText.Length),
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

        var executionSettings = new OpenAIPromptExecutionSettings
        {
            Temperature = 0,
            MaxTokens = 10
        };

        var function = kernel.CreateFunctionFromPrompt(prompt);
        var result = await kernel.InvokeAsync(function, new KernelArguments(executionSettings)
        {
            ["instructions"] = instructions,
            ["postText"] = sanitizedPostText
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

        // Sanitize input text to prevent JSON serialization issues
        var sanitizedPostText = postText.SanitizeForAi() ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "MultiFilter_Started",
            ("PostTextLength", sanitizedPostText.Length),
            ("HasGeneral", !string.IsNullOrWhiteSpace(request.GeneralInstructions)),
            ("HasLike", !string.IsNullOrWhiteSpace(request.LikeInstructions)),
            ("HasComment", !string.IsNullOrWhiteSpace(request.CommentInstructions)),
            ("HasShare", !string.IsNullOrWhiteSpace(request.ShareInstructions)),
            ("HasShareWithComment", !string.IsNullOrWhiteSpace(request.ShareWithCommentInstructions)));

        var kernel = await CreateKernelAsync(FilteringModelId, cancellationToken);

        // Build the prompt with only the provided instructions
        var criteriaList = new List<string>();
        var expectedKeys = new List<string>();

        if (!string.IsNullOrWhiteSpace(request.GeneralInstructions))
        {
            criteriaList.Add($"1. GENERAL: {request.GeneralInstructions}");
            expectedKeys.Add("general");
        }

        if (!string.IsNullOrWhiteSpace(request.LikeInstructions))
        {
            criteriaList.Add($"{criteriaList.Count + 1}. LIKE: {request.LikeInstructions}");
            expectedKeys.Add("like");
        }

        if (!string.IsNullOrWhiteSpace(request.CommentInstructions))
        {
            criteriaList.Add($"{criteriaList.Count + 1}. COMMENT: {request.CommentInstructions}");
            expectedKeys.Add("comment");
        }

        if (!string.IsNullOrWhiteSpace(request.ShareInstructions))
        {
            criteriaList.Add($"{criteriaList.Count + 1}. SHARE: {request.ShareInstructions}");
            expectedKeys.Add("share");
        }

        if (!string.IsNullOrWhiteSpace(request.ShareWithCommentInstructions))
        {
            criteriaList.Add($"{criteriaList.Count + 1}. SHARE_WITH_COMMENT: {request.ShareWithCommentInstructions}");
            expectedKeys.Add("shareWithComment");
        }

        var instructionsText = string.Join("\n\n", criteriaList);
        var keysText = string.Join(", ", expectedKeys.Select(k => $"\"{k}\""));
        var exampleJson = "{" + string.Join(", ", expectedKeys.Select(k => $"\"{k}\": 50")) + "}";

        var prompt = $$$"""
            You are evaluating a LinkedIn post against {{{criteriaList.Count}}} criteria. You MUST return a score for EACH one.

            ## Post Content
            {{$postText}}

            ## Criteria to Evaluate ({{{criteriaList.Count}}} total - you must score ALL of them)
            {{$instructions}}

            ## Required Output
            Return a JSON object with EXACTLY these {{{criteriaList.Count}}} keys: {{{keysText}}}
            Each value must be a number from 0 to 100.

            Expected format: {{{exampleJson}}}

            IMPORTANT: You MUST include ALL {{{criteriaList.Count}}} keys. Missing keys is an error.
            Output ONLY the JSON, no explanation.
            """;

        var executionSettings = new OpenAIPromptExecutionSettings
        {
            Temperature = 0,
            MaxTokens = 100
        };

        var function = kernel.CreateFunctionFromPrompt(prompt);
        var result = await kernel.InvokeAsync(function, new KernelArguments(executionSettings)
        {
            ["instructions"] = instructionsText,
            ["postText"] = sanitizedPostText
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
        // Sanitize input text to prevent JSON serialization issues
        var sanitizedPostText = postText.SanitizeForAi() ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "GenerateComment_Started",
            ("PostTextLength", sanitizedPostText.Length),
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
                ["postText"] = sanitizedPostText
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

    public async Task<string> GenerateCommentReplyAsync(
        string postText,
        string commentText,
        string? commentAuthor,
        string instructions,
        CancellationToken cancellationToken = default)
    {
        // Sanitize input text to prevent JSON serialization issues
        var sanitizedPostText = postText.SanitizeForAi() ?? string.Empty;
        var sanitizedCommentText = commentText.SanitizeForAi() ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "GenerateCommentReply_Started",
            ("PostTextLength", sanitizedPostText.Length),
            ("CommentTextLength", sanitizedCommentText.Length),
            ("CommentAuthor", commentAuthor ?? "unknown"),
            ("InstructionsLength", instructions?.Length ?? 0),
            ("Model", CommentModelId));

        try
        {
            var kernel = await CreateKernelAsync(CommentModelId, cancellationToken);

            var authorContext = !string.IsNullOrWhiteSpace(commentAuthor)
                ? $"You are replying to {commentAuthor}'s comment."
                : "You are replying to another user's comment.";

            var prompt = """
                            You are a real LinkedIn user replying to a comment on a post in your feed.
                            Your goal is to create engagement and invite the person to respond back.

                            ## Your voice
                            {{$instructions}}

                            ## Context
                            {{$authorContext}}

                            ## The original post
                            {{$postText}}

                            ## The comment you are replying to
                            {{$commentText}}

                            ## How to reply (IMPORTANT: invite response)
                            Write exactly as a human would — imperfect, direct, specific.
                            Your reply MUST invite further conversation. End with something that encourages them to respond.

                            Pick ONE of these approaches:
                            - Ask a specific, genuine question about something they said
                            - Share a quick take and ask for their opinion on it
                            - Respectfully challenge a point and ask them to elaborate
                            - Connect their comment to your experience and ask if they've seen something similar

                            Good question examples:
                            - "Have you tried X approach? Curious how that worked for you"
                            - "That's interesting - what made you think about it that way?"
                            - "I've seen something similar. Did you also notice X?"

                            Avoid: generic openers, summarizing what they said, sounding like a LinkedIn influencer,
                            hollow questions like "What do you think?", "Thoughts?", using em dashes.

                            Output only the reply. No quotes, no labels.
                        """;

            var function = kernel.CreateFunctionFromPrompt(prompt);
            var result = await kernel.InvokeAsync(function, new KernelArguments
            {
                ["instructions"] = instructions,
                ["postText"] = sanitizedPostText,
                ["commentText"] = sanitizedCommentText,
                ["authorContext"] = authorContext
            }, cancellationToken);

            var reply = result.GetValue<string>()?.Trim() ?? string.Empty;

            var replyPreview = reply.Length > 100 ? reply[..100] + "..." : reply;

            logger.LogInformationEvent(ModuleName, "GenerateCommentReply_Completed",
                ("ReplyLength", reply.Length),
                ("ReplyPreview", replyPreview));

            return reply;
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, ModuleName, "GenerateCommentReply_Failed",
                ("Error", ex.Message),
                ("Model", CommentModelId));
            throw;
        }
    }

    public async Task<string> GenerateShareWithCommentAsync(
        string postText,
        string instructions,
        CancellationToken cancellationToken = default)
    {
        // Sanitize input text to prevent JSON serialization issues
        var sanitizedPostText = postText.SanitizeForAi() ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "GenerateShareWithComment_Started",
            ("PostTextLength", sanitizedPostText.Length),
            ("InstructionsLength", instructions?.Length ?? 0),
            ("Model", CommentModelId));

        try
        {
            var kernel = await CreateKernelAsync(CommentModelId, cancellationToken);

            var prompt = """
                            You are a real LinkedIn user sharing a post with your own thoughts added.

                            ## Your voice
                            {{$instructions}}

                            ## The post you are sharing
                            {{$postText}}

                            ## How to write your thoughts
                            Write exactly as a human would — imperfect, direct, specific.
                            Your thoughts should add value for your network, not just praise the original post.
                            Pick ONE of these approaches (vary based on the post):
                            - Add your own perspective or experience related to the topic
                            - Highlight why this is relevant to your network
                            - Expand on a specific point with additional insight
                            - Respectfully offer a different angle or consideration

                            Avoid: generic praise like "Great post!", summarizing the post back, sounding like a LinkedIn influencer,
                            using hollow phrases like "This resonated with me", using em dashes, being too promotional.

                            Keep it concise - 2-4 sentences is ideal for share commentary.

                            Output only your thoughts for sharing. No quotes, no labels.
                        """;

            var function = kernel.CreateFunctionFromPrompt(prompt);
            var result = await kernel.InvokeAsync(function, new KernelArguments
            {
                ["instructions"] = instructions,
                ["postText"] = sanitizedPostText
            }, cancellationToken);

            var shareComment = result.GetValue<string>()?.Trim() ?? string.Empty;

            var commentPreview = shareComment.Length > 100 ? shareComment[..100] + "..." : shareComment;

            logger.LogInformationEvent(ModuleName, "GenerateShareWithComment_Completed",
                ("CommentLength", shareComment.Length),
                ("CommentPreview", commentPreview));

            return shareComment;
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, ModuleName, "GenerateShareWithComment_Failed",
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
