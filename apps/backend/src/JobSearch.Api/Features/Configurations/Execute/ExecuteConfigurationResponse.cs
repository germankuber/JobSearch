namespace JobSearch.Api.Features.Configurations.Execute;

public record ExecuteConfigurationResponse(
    bool Success,
    string? Message,
    string? Error);
