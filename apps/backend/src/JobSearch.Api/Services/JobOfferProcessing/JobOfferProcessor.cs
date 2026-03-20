using JobSearch.Api.Extensions;
using JobSearch.Api.Services.AI.Providers;
using JobSearch.Data;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.JobOfferProcessing;
using JobSearch.Infrastructure.Logging;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Services.JobOfferProcessing;

public class JobOfferProcessor(
    ApplicationDbContext dbContext,
    IAiCompletionProviderFactory providerFactory,
    IStructuredLogger<JobOfferProcessor> logger) : IJobOfferProcessor
{
    private const string ModuleName = "job_offer_processing";

    public async Task ProcessAsync(Guid jobOfferId, CancellationToken cancellationToken = default)
    {
        logger.LogInformationEvent(ModuleName, "processing_started", ("JobOfferId", jobOfferId));

        var jobOffer = await dbContext.JobOffers
            .Include(j => j.JobAlertConfiguration)
            .FirstOrDefaultAsync(j => j.Id == jobOfferId, cancellationToken);

        if (jobOffer is null)
        {
            logger.LogWarningEvent(ModuleName, "job_not_found", ("JobOfferId", jobOfferId));
            return;
        }

        if (jobOffer.Status != JobOfferStatus.Pending)
        {
            logger.LogDebugEvent(ModuleName, "already_processed",
                ("JobOfferId", jobOfferId),
                ("Status", jobOffer.Status.ToString()));
            return;
        }

        // Mark as processing
        jobOffer.Status = JobOfferStatus.Processing;
        await dbContext.SaveChangesAsync(cancellationToken);

        var config = jobOffer.JobAlertConfiguration;

        try
        {
            // Check keyword filters first
            var passesKeywordFilter = PassesKeywordFilter(jobOffer, config);

            if (!passesKeywordFilter)
            {
                jobOffer.Status = JobOfferStatus.Rejected;
                jobOffer.ScorePercentage = 0;
                jobOffer.AiReasoning = "Did not pass keyword filters";
                jobOffer.ProcessedAt = DateTime.UtcNow;

                await dbContext.SaveChangesAsync(cancellationToken);

                logger.LogInformationEvent(ModuleName, "filtered_by_keywords",
                    ("JobOfferId", jobOfferId),
                    ("Title", jobOffer.Title));
                return;
            }

            // If no AI prompt, auto-pass
            if (string.IsNullOrWhiteSpace(config.AiFilteringPrompt))
            {
                jobOffer.Status = JobOfferStatus.Matched;
                jobOffer.ScorePercentage = 100;
                jobOffer.AiReasoning = "No AI filtering configured";
                jobOffer.ProcessedAt = DateTime.UtcNow;

                await dbContext.SaveChangesAsync(cancellationToken);

                logger.LogInformationEvent(ModuleName, "no_ai_filtering",
                    ("JobOfferId", jobOfferId),
                    ("Title", jobOffer.Title));
                return;
            }

            // Run AI filtering
            var (score, reasoning) = await RunAiFilteringAsync(jobOffer, config, cancellationToken);

            jobOffer.Status = score >= config.ScoreThreshold ? JobOfferStatus.Matched : JobOfferStatus.Rejected;
            jobOffer.ScorePercentage = score;
            jobOffer.AiReasoning = reasoning;
            jobOffer.ProcessedAt = DateTime.UtcNow;

            await dbContext.SaveChangesAsync(cancellationToken);

            logger.LogInformationEvent(ModuleName, "processing_completed",
                ("JobOfferId", jobOfferId),
                ("Title", jobOffer.Title),
                ("Score", score),
                ("Threshold", config.ScoreThreshold),
                ("Status", jobOffer.Status.ToString()));
        }
        catch (Exception ex)
        {
            jobOffer.Status = JobOfferStatus.Failed;
            jobOffer.AiReasoning = $"Processing failed: {ex.Message}";
            jobOffer.ProcessedAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);

            logger.LogErrorEvent(ex, ModuleName, "processing_failed",
                ("JobOfferId", jobOfferId),
                ("Title", jobOffer.Title));
        }
    }

    private static bool PassesKeywordFilter(Data.Models.JobOffer jobOffer, Data.Models.JobAlertConfiguration config)
    {
        var content = $"{jobOffer.Title} {jobOffer.RawContent}".ToLowerInvariant();

        // Must contain at least one include keyword (if any defined)
        if (config.IncludeKeywords.Count > 0)
        {
            var hasIncludeMatch = config.IncludeKeywords
                .Any(kw => content.Contains(kw.ToLowerInvariant()));

            if (!hasIncludeMatch)
                return false;
        }

        // Must not contain any exclude keyword
        if (config.ExcludeKeywords.Count > 0)
        {
            var hasExcludeMatch = config.ExcludeKeywords
                .Any(kw => content.Contains(kw.ToLowerInvariant()));

            if (hasExcludeMatch)
                return false;
        }

        return true;
    }

    private async Task<(int Score, string? Reasoning)> RunAiFilteringAsync(
        Data.Models.JobOffer jobOffer,
        Data.Models.JobAlertConfiguration config,
        CancellationToken cancellationToken)
    {
        var jobText = $"Title: {jobOffer.Title}\n\n{jobOffer.RawContent}".SanitizeForAi() ?? string.Empty;

        var exampleJson = """{"score": 85, "reasoning": "Strong match for senior role with required experience."}""";

        var prompt = $"""
            You are an expert job evaluator. Your task is to assess how relevant a job posting is for a candidate based on specific criteria.

            ## Evaluation Instructions
            {config.AiFilteringPrompt}

            ## Job Posting Content
            {jobText}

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

        try
        {
            var provider = providerFactory.GetProvider();
            var options = new CompletionOptions
            {
                Model = providerFactory.GetFilteringModel(),
                Temperature = 0,
                MaxTokens = 200
            };

            var resultText = await provider.GetCompletionAsync(prompt, options, cancellationToken);

            var json = System.Text.Json.JsonDocument.Parse(resultText.Trim());
            var root = json.RootElement;

            int score = 0;
            string? reasoning = null;

            if (root.TryGetProperty("score", out var scoreElement) && scoreElement.TryGetInt32(out var s))
                score = Math.Clamp(s, 0, 100);

            if (root.TryGetProperty("reasoning", out var reasoningElement))
                reasoning = reasoningElement.GetString();

            return (score, reasoning);
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, ModuleName, "ai_filtering_error",
                ("JobOfferId", jobOffer.Id),
                ("Title", jobOffer.Title));

            return (0, $"AI filtering error: {ex.Message}");
        }
    }
}
