using JobSearch.Api.Features.ResumeAnalysis.Ats;

namespace JobSearch.Api.Services.AI;

public interface IAtsAnalysisService
{
    Task<AnalyzeResumeAtsResponse> AnalyzeAsync(
        string resumeText,
        string jobDescription,
        string? company,
        CancellationToken cancellationToken = default);
}
