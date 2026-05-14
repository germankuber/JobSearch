namespace JobSearch.Api.Services.AI;

public record TailoredResume(
    string Markdown,
    string DetectedLanguage,
    int CharsIn,
    int CharsOut);

public interface IResumeTailoringService
{
    Task<TailoredResume> TailorAsync(
        string resumeText,
        string jobDescription,
        string? company,
        CancellationToken cancellationToken = default);
}
