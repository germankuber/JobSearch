using JobSearch.Api.Features.LinkedinConfigurations.Shared;

namespace JobSearch.Api.Features.LinkedinConfigurations.Update;

public record UpdateLinkedinConfigurationResponse(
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
    DateTime CreatedAt,
    SearchFilterDto? SearchFilter);
