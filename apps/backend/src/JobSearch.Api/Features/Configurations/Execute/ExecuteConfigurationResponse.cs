namespace JobSearch.Api.Features.Configurations.Execute;

public record ExecuteConfigurationResponse(
    bool Success,
    Guid? ProcessId,
    string? Message,
    string? Error);
