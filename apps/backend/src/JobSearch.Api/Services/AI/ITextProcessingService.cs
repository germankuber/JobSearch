namespace JobSearch.Api.Services.AI;

public interface ITextProcessingService
{
    Task<string> ExtractWritingPatternsAsync(
        string existingPatterns,
        string newContent,
        string description,
        CancellationToken cancellationToken = default);

    Task<string> StandardizeTextAsync(
        string text,
        string? targetLanguage = null,
        CancellationToken cancellationToken = default);

    Task<string> RewriteTextAsync(
        string text,
        string patterns,
        string description,
        string targetLanguage,
        CancellationToken cancellationToken = default);

    Task<string> AnswerQuestionAsync(
        string question,
        string patterns,
        string description,
        string targetLanguage,
        string? jobDescription = null,
        string? resumeText = null,
        CancellationToken cancellationToken = default);
}
