using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.GetAuthorActions;

public record GetTwitterAuthorActionsQuery(
    Guid ConfigurationId,
    int PageNumber = 1,
    int PageSize = 20) : IRequest<IResult>;
