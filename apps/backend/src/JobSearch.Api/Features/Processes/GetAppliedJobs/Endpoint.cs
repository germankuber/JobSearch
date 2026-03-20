using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.Processes.GetAppliedJobs;

public static class Endpoint
{
    public static void MapGetAppliedJobsByProcessEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/processes/{processId:guid}/applied-jobs",
            async (
                Guid processId,
                int? pageNumber,
                int? pageSize,
                AppliedJobStatus? status,
                string? jobTitle,
                string? company,
                IDispatcher dispatcher) =>
                await dispatcher.Send(new GetAppliedJobsQuery(
                    processId,
                    pageNumber ?? 1,
                    pageSize ?? 10,
                    status,
                    jobTitle,
                    company)))
            .WithName(nameof(ProcessesEndpointNames.GetAppliedJobsByProcess))
            .WithTags(nameof(ProcessesTags.Processes))
            .Produces<GetAppliedJobsResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}
