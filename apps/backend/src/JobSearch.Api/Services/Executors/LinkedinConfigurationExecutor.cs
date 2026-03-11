using JobSearch.Api.Services.Browser;
using ConfigurationEntity = JobSearch.Data.Models.Configuration;

namespace JobSearch.Api.Services.Executors;

public class LinkedinConfigurationExecutor(IBrowserAutomation browser) : IConfigurationExecutor
{
    private const string LinkedInJobsUrl = "https://www.linkedin.com/jobs/";
    private const string JobSearchInputSelector = "input[data-view-name='job-search-tyah']";
    private const string LocationInputSelector = "input[placeholder='City, state, or zip code']";

    public async Task<ExecutionResult> ExecuteAsync(ConfigurationEntity configuration, CancellationToken cancellationToken)
    {
        try
        {
            var linkedinConfig = configuration.LinkedinConfiguration;
            if (linkedinConfig == null)
            {
                return new ExecutionResult(false, Error: "LinkedIn configuration not found");
            }

            await using var page = await browser.NewPageAsync(cancellationToken);
            await page.NavigateAsync(LinkedInJobsUrl, cancellationToken);

            // Wait for page to load
            await page.WaitForSelectorAsync(JobSearchInputSelector, cancellationToken);

            // Fill job search input: Title > Skill > Company (in priority order)
            var jobSearchTerm = linkedinConfig.Title
                ?? linkedinConfig.Skill
                ?? linkedinConfig.Company;

            if (!string.IsNullOrEmpty(jobSearchTerm))
            {
                await page.FillAsync(JobSearchInputSelector, jobSearchTerm, cancellationToken);
            }

            // Fill location input: City > Country
            var locationTerm = linkedinConfig.City ?? linkedinConfig.Country;

            if (!string.IsNullOrEmpty(locationTerm))
            {
                await page.FillAsync(LocationInputSelector, locationTerm, cancellationToken);
            }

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
