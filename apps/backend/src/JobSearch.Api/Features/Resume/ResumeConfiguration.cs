using JobSearch.Api.Features.Resume.Upload;
using JobSearch.Api.Features.Resume.Get;
using JobSearch.Api.Features.Resume.Delete;

namespace JobSearch.Api.Features.Resume;

public enum ResumeEndpointNames
{
    UploadResume,
    GetResume,
    DeleteResume
}

public enum ResumeTags
{
    Resume
}

public static class ResumeConfiguration
{
    public static IEndpointRouteBuilder MapResumeFeature(this IEndpointRouteBuilder app)
    {
        app.MapUploadResumeEndpoint();
        app.MapGetResumeEndpoint();
        app.MapDeleteResumeEndpoint();
        return app;
    }
}
