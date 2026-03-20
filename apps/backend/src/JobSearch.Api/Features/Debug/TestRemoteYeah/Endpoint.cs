using JobSearch.Infrastructure.Browser;
using JobSearch.Api.Services.Executors.ExternalJobSites;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.Debug.TestRemoteYeah;

public static class Endpoint
{
    public static void MapTestRemoteYeahEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/debug/test-remoteyeah", async (
            TestRemoteYeahRequest request,
            IBrowserAutomation browser,
            ApplicationDbContext dbContext,
            IExternalJobApplicationHandlerFactory handlerFactory,
            ILogger<TestRemoteYeahRequest> logger,
            CancellationToken cancellationToken) =>
        {
            var logs = new List<string>();

            void Log(string message)
            {
                logs.Add($"[{DateTime.Now:HH:mm:ss.fff}] {message}");
                logger.LogInformation("[TEST-REMOTEYEAH] {Message}", message);
            }

            try
            {
                Log($"URL: {request.Url}");
                Log($"ConfigurationId: {request.ConfigurationId}");

                // Load and validate RemoteYeah configuration
                var configuration = await dbContext.Configurations
                    .Include(c => c.RemoteYeahConfiguration)
                    .FirstOrDefaultAsync(c => c.Id == request.ConfigurationId, cancellationToken);

                if (configuration == null)
                {
                    Log($"ERROR: Configuration not found");
                    return Results.NotFound(new TestRemoteYeahResponse(
                        false, $"Configuration not found: {request.ConfigurationId}", logs, null));
                }

                if (configuration.RemoteYeahConfiguration == null)
                {
                    Log($"ERROR: Not a RemoteYeah configuration");
                    return Results.BadRequest(new TestRemoteYeahResponse(
                        false, $"'{configuration.Name}' is not a RemoteYeah configuration", logs, null));
                }

                Log($"Configuration: {configuration.Name} (RemoteYeah)");

                // Open browser and navigate to URL
                await using var page = await browser.NewPageAsync(cancellationToken);
                Log("Browser created");

                await page.NavigateAsync(request.Url, cancellationToken);
                await page.WaitAsync(3000, cancellationToken);

                var currentUrl = await page.GetUrlAsync(cancellationToken);
                Log($"Current URL: {currentUrl}");

                var pageTitle = await page.GetTitleAsync(cancellationToken);
                Log($"Page title: {pageTitle}");

                // Get handler for this URL (Greenhouse, Ashby, etc.)
                var handler = handlerFactory.GetHandler(currentUrl);

                if (handler == null)
                {
                    var domain = new Uri(currentUrl).Host;
                    Log($"ERROR: No handler for domain: {domain}");
                    return Results.Ok(new TestRemoteYeahResponse(
                        false, $"No handler for domain: {domain}", logs, null));
                }

                Log($"Handler: {handler.Domain}");

                // Extract job info from page title
                var jobTitle = pageTitle?.Split(" - ").FirstOrDefault()?.Trim();
                var company = pageTitle?.Split(" - ").Skip(1).FirstOrDefault()?.Trim();
                Log($"JobTitle: {jobTitle}, Company: {company}");

                // Apply using same infrastructure as RemoteYeahConfigurationExecutor
                var processId = Guid.NewGuid();
                var context = new ExternalApplicationContext(
                    ConfigurationId: configuration.Id,
                    ProcessId: processId,
                    JobUrl: currentUrl,
                    SourceUrl: request.Url,
                    JobTitle: jobTitle,
                    Company: company);

                Log($"ProcessId: {processId}");
                Log(">>> Applying... <<<");

                var result = await handler.ApplyAsync(page, context, cancellationToken);

                Log($"Success: {result.Success}");
                Log($"Applied: {result.Applied}");
                Log($"NeedsAnswers: {result.NeedsAnswers}");
                Log($"AlreadyApplied: {result.AlreadyApplied}");
                Log($"Message: {result.Message}");
                if (result.Error != null) Log($"Error: {result.Error}");

                if (result.AppliedJob != null)
                {
                    Log($"AppliedJob: Id={result.AppliedJob.Id}, Status={result.AppliedJob.Status}");
                }

                return Results.Ok(new TestRemoteYeahResponse(
                    Success: result.Success,
                    Message: result.Message ?? result.Error ?? "Done",
                    Logs: logs,
                    ApplyResult: new ApplyResultDetail(
                        Success: result.Success,
                        Message: result.Message,
                        Error: result.Error,
                        NeedsAnswers: result.NeedsAnswers,
                        Applied: result.Applied,
                        AlreadyApplied: result.AlreadyApplied,
                        AppliedJobId: result.AppliedJob?.Id,
                        AppliedJobStatus: result.AppliedJob?.Status.ToString())));
            }
            catch (Exception ex)
            {
                Log($"EXCEPTION: {ex.GetType().Name}: {ex.Message}");
                Log($"Stack: {ex.StackTrace}");
                return Results.Ok(new TestRemoteYeahResponse(false, ex.Message, logs, null));
            }
        })
        .WithName("TestRemoteYeah")
        .WithTags("Debug")
        .Produces<TestRemoteYeahResponse>();
}

public record TestRemoteYeahRequest(
    string Url,
    Guid ConfigurationId);

public record TestRemoteYeahResponse(
    bool Success,
    string Message,
    List<string> Logs,
    ApplyResultDetail? ApplyResult);

public record ApplyResultDetail(
    bool Success,
    string? Message,
    string? Error,
    bool NeedsAnswers,
    bool Applied,
    bool AlreadyApplied,
    Guid? AppliedJobId,
    string? AppliedJobStatus);
