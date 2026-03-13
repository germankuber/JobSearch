namespace JobSearch.Api.Features.GlobalConfiguration.Get;

public record GetGlobalConfigurationResponse(
    Guid Id,
    string? OpenAiApiKey,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
