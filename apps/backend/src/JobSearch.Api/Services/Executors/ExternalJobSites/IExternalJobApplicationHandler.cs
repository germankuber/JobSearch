using JobSearch.Infrastructure.Browser;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Executors.ExternalJobSites;

public record ExternalApplicationContext(
    Guid ConfigurationId,
    Guid ProcessId,
    string JobUrl,
    string SourceUrl,
    string? JobTitle = null,
    string? Company = null);

public interface IExternalJobApplicationHandler
{
    string Domain { get; }
    Task<ExternalApplicationResult> ApplyAsync(BrowserPage page, ExternalApplicationContext context, CancellationToken cancellationToken);
}

public record ExternalApplicationResult(
    bool Success,
    string? Message = null,
    string? Error = null,
    bool NeedsAnswers = false,
    bool Applied = false,
    bool AlreadyApplied = false,
    AppliedJob? AppliedJob = null);
