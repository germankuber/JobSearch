using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.AppliedJobs.GetById;

public static class Endpoint
{
    public static void MapGetAppliedJobByIdEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/applied-jobs/{id:guid}",
            async (Guid id, IDispatcher dispatcher) =>
                await dispatcher.Send(new GetAppliedJobByIdQuery(id)))
            .WithName(nameof(AppliedJobsEndpointNames.GetAppliedJobById))
            .WithTags(nameof(AppliedJobsTags.AppliedJobs))
            .Produces<GetAppliedJobByIdResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}
