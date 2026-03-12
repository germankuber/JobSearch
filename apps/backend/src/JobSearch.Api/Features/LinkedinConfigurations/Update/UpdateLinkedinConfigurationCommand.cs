using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedinConfigurations.Update;

public record UpdateLinkedinConfigurationCommand(
    Guid Id,
    string Name,
    string? Description,
    string Title,
    string? Skill,
    string? Company,
    string? City,
    string? Country,
    bool EasyApply,
    int MaxNeedsAnswersBeforeStop) : IRequest<IResult>;
