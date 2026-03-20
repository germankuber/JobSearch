namespace JobSearch.Api.Features.JobAlerts.GetAllProviders;

public record GetAllJobAlertProvidersResponse(List<JobAlertProviderDto> Providers);

public record JobAlertProviderDto(
    Guid Id,
    string Name,
    string? Description,
    string Url,
    string FetchType);
