using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.GetAuthorActions;

public record GetAuthorActionsQuery(
    Guid? ConfigurationId = null,
    int Page = 1,
    int PageSize = 50) : IRequest<IResult>;
