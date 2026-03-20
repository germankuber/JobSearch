using JobSearch.Api.Features.LinkedinConfigurations.Shared;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedinConfigurations.Create;

public record CreateLinkedinConfigurationCommand(
    string Name,
    string? Description,
    string Title,
    string? Skill,
    string? Company,
    string? City,
    string? Country,
    bool EasyApply,
    int MaxNeedsAnswersBeforeStop = 2,
    SearchFilterDto? SearchFilter = null) : IRequest<IResult>;
