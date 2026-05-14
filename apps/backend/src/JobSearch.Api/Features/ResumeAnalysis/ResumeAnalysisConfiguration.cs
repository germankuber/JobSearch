using JobSearch.Api.Features.ResumeAnalysis.Ats;

namespace JobSearch.Api.Features.ResumeAnalysis;

public enum ResumeAnalysisEndpointNames
{
    AnalyzeResumeAts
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
        return app;
    }
}
