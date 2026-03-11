using JobSearch.Api.Features.Processes.GetByConfiguration;
using JobSearch.Api.Features.Processes.GetAppliedJobs;

namespace JobSearch.Api.Features.Processes;

public enum ProcessesEndpointNames
{
    GetProcessesByConfiguration,
    GetAppliedJobsByProcess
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
        return app;
    }
}
