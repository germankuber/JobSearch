using JobSearch.Api.Extensions;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.AI.Providers;

namespace JobSearch.Api.Features.JobAlerts.TestFiltering;

public class TestJobAlertFilteringHandler(
    IAiCompletionProviderFactory providerFactory,
    IStructuredLogger<TestJobAlertFilteringHandler> logger)
    : IRequestHandler<TestJobAlertFilteringCommand, IResult>
{
    private const string ModuleName = "job_alerts";

    public async Task<IResult> OnHandle(TestJobAlertFilteringCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.JobPostingText))
        {
            return Results.BadRequest("Job posting text is required");
        }

        if (string.IsNullOrWhiteSpace(request.AiFilteringPrompt))
        {
            return Results.BadRequest("AI filtering prompt is required");
        }

        var sanitizedJobText = request.JobPostingText.SanitizeForAi() ?? string.Empty;

        logger.LogInformationEvent(ModuleName, "test_filtering_started",
            ("JobTextLength", sanitizedJobText.Length),
            ("PromptLength", request.AiFilteringPrompt.Length),
            ("Threshold", request.Threshold));

        var exampleJson = """{"score": 85, "reasoning": "Strong match for senior role with required Rust experience, but missing ZK proof requirements."}""";

        var prompt = $"""
            You are an expert job evaluator. Your task is to assess how relevant a job posting is for a candidate based on specific criteria.

            ## Evaluation Instructions
            {request.AiFilteringPrompt}

            ## Job Posting Content
            {sanitizedJobText}

            ## Your Task
            Evaluate how well this job posting matches the criteria in the instructions.

            ## CRITICAL: Output Format
            You MUST respond with ONLY a JSON object with two fields:
            - "score": an integer between 0 and 100 representing the relevance percentage
            - "reasoning": a brief explanation (1-2 sentences) of why you gave this score

            Example response:
            {exampleJson}

            DO NOT include any text outside the JSON object.
            """;

        var provider = providerFactory.GetProvider();
        var options = new CompletionOptions
        {
            Model = providerFactory.GetFilteringModel(),
            Temperature = 0,
            MaxTokens = 200
        };

        var resultText = await provider.GetCompletionAsync(prompt, options, cancellationToken);

        logger.LogInformationEvent(ModuleName, "test_filtering_raw_result",
            ("RawResult", resultText.Length > 300 ? resultText[..300] : resultText));

        int score = 0;
        string? reasoning = null;

        try
        {
            var json = System.Text.Json.JsonDocument.Parse(resultText.Trim());
            var root = json.RootElement;

            if (root.TryGetProperty("score", out var scoreElement) && scoreElement.TryGetInt32(out var s))
                score = Math.Clamp(s, 0, 100);

            if (root.TryGetProperty("reasoning", out var reasoningElement))
                reasoning = reasoningElement.GetString();
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent(ModuleName, "test_filtering_parse_error",
                ("RawResult", resultText),
                ("Error", ex.Message));

            if (int.TryParse(resultText.Trim(), out var parsedScore))
            {
                score = Math.Clamp(parsedScore, 0, 100);
            }
        }

        var jobPreview = request.JobPostingText.Length > 150
            ? request.JobPostingText[..150] + "..."
            : request.JobPostingText;

        var passed = score >= request.Threshold;

        logger.LogInformationEvent(ModuleName, "test_filtering_completed",
            ("Score", score),
            ("Threshold", request.Threshold),
            ("Passed", passed));

        var response = new TestJobAlertFilteringResponse(
            jobPreview,
            request.Threshold,
            score,
            passed,
            reasoning);

        return Results.Ok(response);
    }
}
