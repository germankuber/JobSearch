using JobSearch.Api.Interfaces;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.JobOffers.GetAll;

public static class Endpoint
{
    public static void MapGetAllJobOffersEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/job-offers", async (
            Guid? configurationId,
            JobOfferStatus? status,
            int? minScore,
            int? maxScore,
            string? titleFilter,
            int page,
            int pageSize,
            IDispatcher dispatcher) =>
            await dispatcher.Send(new GetAllJobOffersQuery(
                configurationId,
                status,
                minScore,
                maxScore,
                titleFilter,
                page > 0 ? page : 1,
                pageSize > 0 ? pageSize : 20)))
            .WithName(nameof(JobOffersEndpointNames.GetAllJobOffers))
            .WithTags(nameof(JobOffersTags.JobOffers))
            .Produces<GetAllJobOffersResponse>(StatusCodes.Status200OK);
}
