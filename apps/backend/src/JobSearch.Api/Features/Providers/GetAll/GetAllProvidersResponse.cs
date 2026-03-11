using JobSearch.Data.Models;

namespace JobSearch.Api.Features.Providers.GetAll;

public record GetAllProvidersResponse(
    List<ProviderDto> Providers);

public record ProviderDto(
    Guid Id,
    ProviderType Name,
    string? Description,
    DateTime CreatedAt);
