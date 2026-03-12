using JobSearch.Api.Features.Processes.GetByConfiguration;
using JobSearch.Api.Features.Processes.GetAppliedJobs;
using JobSearch.Api.Features.Processes.GetFeedPosts;
using JobSearch.Api.Features.Processes.Stream;

namespace JobSearch.Api.Features.Processes;

public enum ProcessesEndpointNames
{
    GetProcessesByConfiguration,
    GetAppliedJobsByProcess,
    GetFeedPosts,
    StreamProcessEvents
}

public enum ProcessesTags
{
    Processes
}

public static class ProcessesFeatureExtensions
{
    public static IEndpointRouteBuilder MapProcessesFeature(this IEndpointRouteBuilder app)
    {
        app.MapGetProcessesByConfigurationEndpoint();
        app.MapGetAppliedJobsByProcessEndpoint();
        app.MapGetFeedPostsEndpoint();
        app.MapProcessStreamEndpoint();
        return app;
    }
}
