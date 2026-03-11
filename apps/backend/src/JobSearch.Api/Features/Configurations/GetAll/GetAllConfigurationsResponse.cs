using JobSearch.Data.Models;

namespace JobSearch.Api.Features.Configurations.GetAll;

public record GetAllConfigurationsResponse(
    List<ConfigurationDto> Configurations);

public record ConfigurationDto(
    Guid Id,
    string Name,
    string? Description,
    ProviderType ProviderName,
    Guid ProviderId,
    DateTime CreatedAt,
    int PendingQuestionsCount,
    int ProcessCount,
    int TotalApplicationsCount);
