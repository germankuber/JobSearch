using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.AppliedJobs.Cancel;

public static class Endpoint
{
    public static void MapCancelAppliedJobEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/applied-jobs/{id:guid}/cancel",
            async (Guid id, IDispatcher dispatcher) =>
                await dispatcher.Send(new CancelAppliedJobCommand(id)))
            .WithName(nameof(AppliedJobsEndpointNames.CancelAppliedJob))
            .WithTags(nameof(AppliedJobsTags.AppliedJobs))
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}
