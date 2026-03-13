namespace JobSearch.Api.Features.GlobalConfiguration.Create;

public record CreateGlobalConfigurationResponse(
    Guid Id,
    string? OpenAiApiKey,
    DateTime CreatedAt);
