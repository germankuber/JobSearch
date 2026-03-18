using JobSearch.Data.Models;

namespace JobSearch.Api.Services.SearchFiltering;

public record SearchFilterResult(
    bool ShouldProcess,
    string? SkipReason = null,
    int? AiScore = null);

public interface ISearchFilterService
{
    /// <summary>
    /// Evaluates content against search filters (keywords and optional AI filtering).
    /// </summary>
    /// <param name="searchFilter">The search filter configuration</param>
    /// <param name="content">The text content to evaluate (job description, post text, etc.)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Result indicating whether the content should be processed</returns>
    Task<SearchFilterResult> EvaluateAsync(
        SearchFilter searchFilter,
        string content,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if content passes keyword filters only (no AI).
    /// </summary>
    bool PassesKeywordFilters(SearchFilter searchFilter, string content);
}
