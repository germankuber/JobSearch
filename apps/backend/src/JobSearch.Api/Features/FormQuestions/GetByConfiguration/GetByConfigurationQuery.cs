using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.FormQuestions.GetByConfiguration;

public record GetByConfigurationQuery(
    Guid ConfigurationId,
    bool OnlyPending = true) : IRequest<IResult>;
