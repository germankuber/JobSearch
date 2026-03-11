namespace JobSearch.Api.Features.Providers.GetAll;

public record GetAllProvidersResponse(
    List<ProviderDto> Providers);

public record ProviderDto(
    Guid Id,
    string Name,
    string? Description,
    DateTime CreatedAt);
