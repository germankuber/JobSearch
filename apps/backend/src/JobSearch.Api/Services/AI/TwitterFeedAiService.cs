using JobSearch.Api.Configuration;
using JobSearch.Api.Extensions;
using JobSearch.Api.Interfaces;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace JobSearch.Api.Services.AI;

public class TwitterFeedAiService(
    ApplicationDbContext dbContext,
    IStructuredLogger<TwitterFeedAiService> logger,
    IOptions<TwitterAiProviderSettings> settings) : ITwitterFeedAiService
{
    private readonly TwitterAiProviderSettings _settings = settings.Value;
    private const string ModuleName = "TwitterFeedAi";

    public async Task<int> EvaluateTweetRelevanceAsync(
        string tweetText,
        string instructions,
        CancellationToken cancellationToken = default)
    {
        var sanitizedTweetText = tweetText.SanitizeForAi() ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "EvaluateRelevance_Started",
            ("TweetTextLength", sanitizedTweetText.Length),
            ("InstructionsLength", instructions?.Length ?? 0));

        var kernel = await CreateKernelAsync(_settings.FilteringModelId, cancellationToken);

        var prompt = """
            You are an expert content evaluator. Your task is to assess how relevant a tweet is based on specific criteria.

            ## Evaluation Instructions
            {{$instructions}}

            ## Tweet Content
            {{$tweetText}}

            ## Your Task
            Evaluate how well this tweet matches the criteria in the instructions.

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
            ["tweetText"] = sanitizedTweetText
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

    public async Task<TwitterMultiFilterResult> EvaluateTweetMultiFilterAsync(
        string tweetText,
        TwitterMultiFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var hasAnyInstructions = !string.IsNullOrWhiteSpace(request.GeneralInstructions) ||
                                  !string.IsNullOrWhiteSpace(request.LikeInstructions) ||
                                  !string.IsNullOrWhiteSpace(request.ReplyInstructions) ||
                                  !string.IsNullOrWhiteSpace(request.RetweetInstructions) ||
                                  !string.IsNullOrWhiteSpace(request.QuoteTweetInstructions);

        if (!hasAnyInstructions)
        {
            return new TwitterMultiFilterResult(null, null, null, null, null);
        }

        var sanitizedTweetText = tweetText.SanitizeForAi() ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "MultiFilter_Started",
            ("TweetTextLength", sanitizedTweetText.Length),
            ("HasGeneral", !string.IsNullOrWhiteSpace(request.GeneralInstructions)),
            ("HasLike", !string.IsNullOrWhiteSpace(request.LikeInstructions)),
            ("HasReply", !string.IsNullOrWhiteSpace(request.ReplyInstructions)),
            ("HasRetweet", !string.IsNullOrWhiteSpace(request.RetweetInstructions)),
            ("HasQuoteTweet", !string.IsNullOrWhiteSpace(request.QuoteTweetInstructions)));

        var kernel = await CreateKernelAsync(_settings.FilteringModelId, cancellationToken);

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

        if (!string.IsNullOrWhiteSpace(request.ReplyInstructions))
        {
            criteriaList.Add($"{criteriaList.Count + 1}. REPLY: {request.ReplyInstructions}");
            expectedKeys.Add("reply");
        }

        if (!string.IsNullOrWhiteSpace(request.RetweetInstructions))
        {
            criteriaList.Add($"{criteriaList.Count + 1}. RETWEET: {request.RetweetInstructions}");
            expectedKeys.Add("retweet");
        }

        if (!string.IsNullOrWhiteSpace(request.QuoteTweetInstructions))
        {
            criteriaList.Add($"{criteriaList.Count + 1}. QUOTE_TWEET: {request.QuoteTweetInstructions}");
            expectedKeys.Add("quoteTweet");
        }

        var instructionsText = string.Join("\n\n", criteriaList);
        var keysText = string.Join(", ", expectedKeys.Select(k => $"\"{k}\""));
        var exampleJson = "{" + string.Join(", ", expectedKeys.Select(k => $"\"{k}\": 50")) + "}";

        var prompt = $$$"""
            You are evaluating a tweet against {{{criteriaList.Count}}} criteria. You MUST return a score for EACH one.

            ## Tweet Content
            {{$tweetText}}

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
            ["tweetText"] = sanitizedTweetText
        }, cancellationToken);

        var resultText = result.GetValue<string>()?.Trim() ?? "{}";

        logger.LogInformationEvent(ModuleName, "MultiFilter_RawResult",
            ("RawResult", resultText.Length > 200 ? resultText[..200] : resultText));

        int? generalScore = null, likeScore = null, replyScore = null, retweetScore = null, quoteTweetScore = null;

        try
        {
            var json = System.Text.Json.JsonDocument.Parse(resultText);
            var root = json.RootElement;

            if (root.TryGetProperty("general", out var gen) && gen.TryGetInt32(out var g))
                generalScore = Math.Clamp(g, 0, 100);

            if (root.TryGetProperty("like", out var lik) && lik.TryGetInt32(out var l))
                likeScore = Math.Clamp(l, 0, 100);

            if (root.TryGetProperty("reply", out var rep) && rep.TryGetInt32(out var r))
                replyScore = Math.Clamp(r, 0, 100);

            if (root.TryGetProperty("retweet", out var ret) && ret.TryGetInt32(out var rt))
                retweetScore = Math.Clamp(rt, 0, 100);

            if (root.TryGetProperty("quoteTweet", out var qt) && qt.TryGetInt32(out var qts))
                quoteTweetScore = Math.Clamp(qts, 0, 100);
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
            ("ReplyScore", replyScore?.ToString() ?? "null"),
            ("RetweetScore", retweetScore?.ToString() ?? "null"),
            ("QuoteTweetScore", quoteTweetScore?.ToString() ?? "null"));

        return new TwitterMultiFilterResult(generalScore, likeScore, replyScore, retweetScore, quoteTweetScore);
    }

    public async Task<string> GenerateReplyAsync(
        string tweetText,
        string instructions,
        CancellationToken cancellationToken = default)
    {
        var sanitizedTweetText = tweetText.SanitizeForAi() ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "GenerateReply_Started",
            ("TweetTextLength", sanitizedTweetText.Length),
            ("InstructionsLength", instructions?.Length ?? 0),
            ("Model", _settings.ReplyModelId));

        try
        {
            var kernel = await CreateKernelAsync(_settings.ReplyModelId, cancellationToken);

            var prompt = """
                            You are a real Twitter/X user replying to tweets in your feed.

                            ## Your voice
                            {{$instructions}}

                            ## The tweet
                            {{$tweetText}}

                            ## How to reply
                            Write exactly as a human would — imperfect, direct, specific.
                            Keep it concise (Twitter has character limits).
                            Pick ONE of these approaches (vary based on the tweet):
                            - Share a short personal take or experience
                            - Respectfully push back or add nuance
                            - Ask a genuine question you actually want answered
                            - Highlight one specific detail that struck you

                            Avoid: generic openers, summarizing the tweet back, sounding like a bot,
                            ending with hollow questions like "What do you think?", using em dashes.

                            Output only the reply. No quotes, no labels.
                        """;

            var function = kernel.CreateFunctionFromPrompt(prompt);
            var result = await kernel.InvokeAsync(function, new KernelArguments
            {
                ["instructions"] = instructions,
                ["tweetText"] = sanitizedTweetText
            }, cancellationToken);

            var reply = result.GetValue<string>()?.Trim() ?? string.Empty;

            var replyPreview = reply.Length > 100 ? reply[..100] + "..." : reply;

            logger.LogInformationEvent(ModuleName, "GenerateReply_Completed",
                ("ReplyLength", reply.Length),
                ("ReplyPreview", replyPreview));

            return reply;
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, ModuleName, "GenerateReply_Failed",
                ("Error", ex.Message),
                ("Model", _settings.ReplyModelId));
            throw;
        }
    }

    public async Task<string> GenerateReplyToReplyAsync(
        string tweetText,
        string replyText,
        string? replyAuthor,
        string instructions,
        CancellationToken cancellationToken = default)
    {
        var sanitizedTweetText = tweetText.SanitizeForAi() ?? string.Empty;
        var sanitizedReplyText = replyText.SanitizeForAi() ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "GenerateReplyToReply_Started",
            ("TweetTextLength", sanitizedTweetText.Length),
            ("ReplyTextLength", sanitizedReplyText.Length),
            ("ReplyAuthor", replyAuthor ?? "unknown"),
            ("InstructionsLength", instructions?.Length ?? 0),
            ("Model", _settings.ReplyModelId));

        try
        {
            var kernel = await CreateKernelAsync(_settings.ReplyModelId, cancellationToken);

            var authorContext = !string.IsNullOrWhiteSpace(replyAuthor)
                ? $"You are replying to @{replyAuthor}'s reply."
                : "You are replying to another user's reply.";

            var prompt = """
                            You are a real Twitter/X user replying to a reply on a tweet in your feed.
                            Your goal is to create engagement and invite the person to respond back.

                            ## Your voice
                            {{$instructions}}

                            ## Context
                            {{$authorContext}}

                            ## The original tweet
                            {{$tweetText}}

                            ## The reply you are responding to
                            {{$replyText}}

                            ## How to reply (IMPORTANT: invite response)
                            Write exactly as a human would — imperfect, direct, specific.
                            Keep it concise (Twitter has character limits).
                            Your reply MUST invite further conversation. End with something that encourages them to respond.

                            Pick ONE of these approaches:
                            - Ask a specific, genuine question about something they said
                            - Share a quick take and ask for their opinion on it
                            - Respectfully challenge a point and ask them to elaborate
                            - Connect their reply to your experience and ask if they've seen something similar

                            Good question examples:
                            - "Have you tried X approach? Curious how that worked for you"
                            - "That's interesting - what made you think about it that way?"
                            - "I've seen something similar. Did you also notice X?"

                            Avoid: generic openers, summarizing what they said, sounding like a bot,
                            hollow questions like "What do you think?", "Thoughts?", using em dashes.

                            Output only the reply. No quotes, no labels.
                        """;

            var function = kernel.CreateFunctionFromPrompt(prompt);
            var result = await kernel.InvokeAsync(function, new KernelArguments
            {
                ["instructions"] = instructions,
                ["tweetText"] = sanitizedTweetText,
                ["replyText"] = sanitizedReplyText,
                ["authorContext"] = authorContext
            }, cancellationToken);

            var reply = result.GetValue<string>()?.Trim() ?? string.Empty;

            var replyPreview = reply.Length > 100 ? reply[..100] + "..." : reply;

            logger.LogInformationEvent(ModuleName, "GenerateReplyToReply_Completed",
                ("ReplyLength", reply.Length),
                ("ReplyPreview", replyPreview));

            return reply;
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, ModuleName, "GenerateReplyToReply_Failed",
                ("Error", ex.Message),
                ("Model", _settings.ReplyModelId));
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
