using JobSearch.Api.Features.Processes.GetByConfiguration;
using JobSearch.Api.Features.Processes.GetAppliedJobs;
using JobSearch.Api.Features.Processes.GetFeedPosts;
using JobSearch.Api.Features.Processes.ApproveFeedPost;
using JobSearch.Api.Features.Processes.RejectFeedPost;
using JobSearch.Api.Features.Processes.Stream;
using JobSearch.Api.Features.Processes.StreamFeed;

namespace JobSearch.Api.Features.Processes;

public enum ProcessesEndpointNames
{
    GetProcessesByConfiguration,
    GetAppliedJobsByProcess,
    GetFeedPosts,
    ApproveFeedPost,
    RejectFeedPost,
    StreamProcessEvents,
    StreamFeedProcessEvents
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
        app.MapApproveFeedPostEndpoint();
        app.MapRejectFeedPostEndpoint();
        app.MapProcessStreamEndpoint();
        app.MapFeedStreamEndpoint();
        return app;
    }
}
