using JobSearch.Api.Features.LinkedinConfigurations.Shared;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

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
    int MaxNeedsAnswersBeforeStop,
    SearchFilterDto? SearchFilter) : IRequest<IResult>;
