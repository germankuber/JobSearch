using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Executors;

public interface IConfigurationExecutor
{
    Task<ExecutionResult> ExecuteAsync(JobApplicationProcess process, CancellationToken cancellationToken);
}

public record ExecutionResult(
    bool Success,
    string? Message = null,
    string? Error = null,
    bool NeedsAnswers = false);
