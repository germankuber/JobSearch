using Microsoft.Playwright;
using ConfigurationEntity = JobSearch.Data.Models.Configuration;

namespace JobSearch.Api.Services.Executors;

public class LinkedinConfigurationExecutor : IConfigurationExecutor
{
    private const string LinkedInJobsUrl = "https://www.linkedin.com/jobs/";
    private const string ChromeDebugUrl = "http://localhost:9222";

    public async Task<ExecutionResult> ExecuteAsync(ConfigurationEntity configuration, CancellationToken cancellationToken)
    {
        try
        {
            var linkedinConfig = configuration.LinkedinConfiguration;
            if (linkedinConfig == null)
            {
                return new ExecutionResult(false, Error: "LinkedIn configuration not found");
            }

            var playwright = await Playwright.CreateAsync();
            var browser = await playwright.Chromium.ConnectOverCDPAsync(ChromeDebugUrl);
            var context = browser.Contexts[0];
            var page = await context.NewPageAsync();
            await page.GotoAsync(LinkedInJobsUrl);

            return new ExecutionResult(
                true,
                Message: $"Browser opened to LinkedIn Jobs for configuration '{configuration.Name}'");
        }
        catch (Exception ex)
        {
            return new ExecutionResult(false, Error: ex.Message);
        }
    }
}
