using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.FormQuestions.GetByConfiguration;

public record GetByConfigurationQuery(
    Guid ConfigurationId,
    bool OnlyPending = true,
    int Page = 1,
    int PageSize = 10) : IRequest<IResult>;
