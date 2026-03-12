using JobSearch.Api.Services.Browser;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Executors.ExternalJobSites;

public record ExternalApplicationContext(
    Guid ConfigurationId,
    Guid ProcessId,
    string JobUrl,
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
    AppliedJob? AppliedJob = null);
