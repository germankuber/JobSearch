using JobSearch.Api.Features.AppliedJobs.Cancel;
using JobSearch.Api.Features.AppliedJobs.GetById;

namespace JobSearch.Api.Features.AppliedJobs;

public enum AppliedJobsEndpointNames
{
    GetAppliedJobById,
    CancelAppliedJob
}

public enum AppliedJobsTags
{
    AppliedJobs
}

public static class AppliedJobsConfiguration
{
    public static IEndpointRouteBuilder MapAppliedJobsFeature(this IEndpointRouteBuilder app)
    {
        app.MapGetAppliedJobByIdEndpoint();
        app.MapCancelAppliedJobEndpoint();
        return app;
    }
}
