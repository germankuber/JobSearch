using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.GetAuthorActions;

public record GetTwitterAuthorActionsQuery(
    Guid ConfigurationId,
    int PageNumber = 1,
    int PageSize = 20) : IRequest<IResult>;
