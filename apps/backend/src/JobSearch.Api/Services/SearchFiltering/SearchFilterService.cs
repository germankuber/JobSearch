using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace JobSearch.Api.Services.SearchFiltering;

public class SearchFilterService(
    ApplicationDbContext dbContext,
    IStructuredLogger<SearchFilterService> logger) : ISearchFilterService
{
    private const string FilteringModelId = "gpt-4o-mini";
    private const string ModuleName = "SearchFilter";

    public async Task<SearchFilterResult> EvaluateAsync(
        SearchFilter searchFilter,
        string content,
        CancellationToken cancellationToken = default)
    {
        // First check keyword filters
        if (!PassesKeywordFilters(searchFilter, content))
        {
            var reason = DetermineKeywordSkipReason(searchFilter, content);
            logger.LogInformationEvent(ModuleName, "filtered_by_keywords",
                ("Reason", reason));
            return new SearchFilterResult(false, reason);
        }

        // If AI filtering is disabled or no instructions, pass
        if (!searchFilter.AiFilteringEnabled || string.IsNullOrWhiteSpace(searchFilter.AiFilteringInstructions))
        {
            return new SearchFilterResult(true);
        }

        // Apply AI filtering
        try
        {
            var score = await EvaluateWithAiAsync(content, searchFilter.AiFilteringInstructions, cancellationToken);

            if (score < searchFilter.AiFilteringThreshold)
            {
                logger.LogInformationEvent(ModuleName, "filtered_by_ai",
                    ("Score", score),
                    ("Threshold", searchFilter.AiFilteringThreshold));
                return new SearchFilterResult(false, $"AI score {score}% below threshold {searchFilter.AiFilteringThreshold}%", score);
            }

            logger.LogInformationEvent(ModuleName, "passed_ai_filter",
                ("Score", score),
                ("Threshold", searchFilter.AiFilteringThreshold));
            return new SearchFilterResult(true, AiScore: score);
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent(ModuleName, "ai_filter_error",
                ("Error", ex.Message));
            // On AI error, pass the content (fail open)
            return new SearchFilterResult(true);
        }
    }

    public bool PassesKeywordFilters(SearchFilter searchFilter, string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return true;

        var lowerContent = content.ToLowerInvariant();

        // Check include keywords - if any are specified, content must match at least one
        if (searchFilter.IncludeKeywords.Count > 0)
        {
            var hasIncludeMatch = searchFilter.IncludeKeywords
                .Any(k => lowerContent.Contains(k.ToLowerInvariant()));

            if (!hasIncludeMatch)
                return false;
        }

        // Check exclude keywords - if any match, reject the content
        if (searchFilter.ExcludeKeywords.Count > 0)
        {
            var hasExcludeMatch = searchFilter.ExcludeKeywords
                .Any(k => lowerContent.Contains(k.ToLowerInvariant()));

            if (hasExcludeMatch)
                return false;
        }

        return true;
    }

    private string DetermineKeywordSkipReason(SearchFilter searchFilter, string content)
    {
        var lowerContent = content.ToLowerInvariant();

        // Check if failed due to missing include keyword
        if (searchFilter.IncludeKeywords.Count > 0)
        {
            var hasIncludeMatch = searchFilter.IncludeKeywords
                .Any(k => lowerContent.Contains(k.ToLowerInvariant()));

            if (!hasIncludeMatch)
                return $"Missing required keywords: {string.Join(", ", searchFilter.IncludeKeywords)}";
        }

        // Check if failed due to exclude keyword
        var matchedExclude = searchFilter.ExcludeKeywords
            .FirstOrDefault(k => lowerContent.Contains(k.ToLowerInvariant()));

        if (matchedExclude != null)
            return $"Contains excluded keyword: {matchedExclude}";

        return "Unknown keyword filter failure";
    }

    private async Task<int> EvaluateWithAiAsync(
        string content,
        string instructions,
        CancellationToken cancellationToken)
    {
        logger.LogInformationEvent(ModuleName, "ai_evaluation_started",
            ("ContentLength", content.Length),
            ("InstructionsLength", instructions.Length));

        var kernel = await CreateKernelAsync(cancellationToken);

        var prompt = """
            You are an expert job posting evaluator. Your task is to assess how relevant a job posting is based on specific criteria.

            ## Evaluation Criteria
            {{$instructions}}

            ## Job Posting Content
            {{$content}}

            ## Your Task
            Evaluate how well this job posting matches the criteria in the instructions.

            ## CRITICAL: Output Format
            You MUST respond with ONLY a single integer between 0 and 100 representing the relevance percentage.
            - 0 = Completely irrelevant, does not match criteria at all
            - 50 = Somewhat relevant, partially matches criteria
            - 100 = Perfectly relevant, matches all criteria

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
            ["content"] = content
        }, cancellationToken);

        var resultText = result.GetValue<string>()?.Trim() ?? "0";

        if (!int.TryParse(resultText, out var percentage))
        {
            logger.LogWarningEvent(ModuleName, "ai_parse_error",
                ("RawResult", resultText));
            percentage = 0;
        }

        percentage = Math.Clamp(percentage, 0, 100);

        logger.LogInformationEvent(ModuleName, "ai_evaluation_completed",
            ("Score", percentage));

        return percentage;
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
        builder.AddOpenAIChatCompletion(FilteringModelId, globalConfig.OpenAiApiKey);

        return builder.Build();
    }
}
