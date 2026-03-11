using ConfigurationEntity = JobSearch.Data.Models.Configuration;

namespace JobSearch.Api.Services.Executors;

public interface IConfigurationExecutor
{
    Task<ExecutionResult> ExecuteAsync(ConfigurationEntity configuration, CancellationToken cancellationToken);
}

public record ExecutionResult(
    bool Success,
    string? Message = null,
    string? Error = null);
