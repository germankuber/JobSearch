using JobSearch.Api.Interfaces;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.JobOffers.GetAll;

public record GetAllJobOffersQuery(
    Guid? ConfigurationId,
    JobOfferStatus? Status,
    int? MinScore,
    int? MaxScore,
    int Page = 1,
    int PageSize = 20) : IRequest<IResult>;
