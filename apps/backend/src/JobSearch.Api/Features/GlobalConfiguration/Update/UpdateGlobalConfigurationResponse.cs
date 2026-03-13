namespace JobSearch.Api.Features.GlobalConfiguration.Update;

public record UpdateGlobalConfigurationResponse(
    Guid Id,
    string? OpenAiApiKey,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
