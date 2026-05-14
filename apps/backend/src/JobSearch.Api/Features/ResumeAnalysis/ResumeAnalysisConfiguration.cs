using JobSearch.Api.Features.ResumeAnalysis.Ats;
using JobSearch.Api.Features.ResumeAnalysis.Tailor;

namespace JobSearch.Api.Features.ResumeAnalysis;

public enum ResumeAnalysisEndpointNames
{
    AnalyzeResumeAts,
    TailorResume
}

public enum ResumeAnalysisTags
{
    ResumeAnalysis
}

public static class ResumeAnalysisConfiguration
{
    public static IEndpointRouteBuilder MapResumeAnalysisFeature(this IEndpointRouteBuilder app)
    {
        app.MapAnalyzeResumeAtsEndpoint();
        app.MapTailorResumeEndpoint();
        return app;
    }
}
