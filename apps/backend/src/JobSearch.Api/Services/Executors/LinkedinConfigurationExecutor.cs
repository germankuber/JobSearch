using System.Web;
using JobSearch.Api.Services.Browser;
using ConfigurationEntity = JobSearch.Data.Models.Configuration;

namespace JobSearch.Api.Services.Executors;

public class LinkedinConfigurationExecutor(IBrowserAutomation browser) : IConfigurationExecutor
{
    private const string LinkedInJobsSearchUrl = "https://www.linkedin.com/jobs/search/";

    // LinkedIn selectors
    private const string JobListItemSelector = "li[data-occludable-job-id]";
    private const string JobCardLinkSelector = ".job-card-container__link";
    private const string EasyApplyButtonSelector = ".jobs-apply-button";
    private const string PrimaryButtonSelector = ".artdeco-button--primary";
    private const string ModalSelector = ".jobs-easy-apply-modal";

    public async Task<ExecutionResult> ExecuteAsync(ConfigurationEntity configuration, CancellationToken cancellationToken)
    {
        try
        {
            var linkedinConfig = configuration.LinkedinConfiguration;
            if (linkedinConfig == null)
            {
                return new ExecutionResult(false, Error: "LinkedIn configuration not found");
            }

            var url = BuildSearchUrl(linkedinConfig);

            await using var page = await browser.NewPageAsync(cancellationToken);
            await page.NavigateAsync(url, cancellationToken);

            // Wait for job list to load
            await page.WaitAsync(3000, cancellationToken);

            // Check if we have job results
            var jobCount = await page.CountAsync(JobListItemSelector, cancellationToken);
            if (jobCount == 0)
            {
                return new ExecutionResult(false, Error: "No jobs found for this search");
            }

            // Click first job card
            await page.ClickNthAsync(JobCardLinkSelector, 0, cancellationToken);
            await page.WaitAsync(2000, cancellationToken);

            // Click Easy Apply button
            var hasEasyApply = await page.IsVisibleAsync(EasyApplyButtonSelector, cancellationToken);
            if (!hasEasyApply)
            {
                return new ExecutionResult(false, Error: "This job does not have Easy Apply");
            }

            await page.ClickAsync(EasyApplyButtonSelector, cancellationToken);
            await page.WaitAsync(2000, cancellationToken);

            // Wait for modal to appear
            await page.WaitForSelectorAsync(ModalSelector, cancellationToken);

            // Check if first step is Contact Info and click Next
            var formText = await page.GetTextContentAsync(ModalSelector, cancellationToken);
            if (formText is not null && formText.Contains("Contact info", StringComparison.OrdinalIgnoreCase))
            {
                await page.ClickAsync(PrimaryButtonSelector, cancellationToken);
                await page.WaitAsync(1500, cancellationToken);
            }

            return new ExecutionResult(
                true,
                Message: $"Easy Apply started for first job in configuration '{configuration.Name}'");
        }
        catch (Exception ex)
        {
            return new ExecutionResult(false, Error: ex.Message);
        }
    }

    private static string BuildSearchUrl(JobSearch.Data.Models.LinkedinConfiguration config)
    {
        var queryParams = HttpUtility.ParseQueryString(string.Empty);

        // Keywords: Title > Skill > Company (in priority order)
        var keywords = config.Title ?? config.Skill ?? config.Company;
        if (!string.IsNullOrEmpty(keywords))
        {
            queryParams["keywords"] = keywords;
        }

        // Location: City > Country
        var location = config.City ?? config.Country;
        if (!string.IsNullOrEmpty(location))
        {
            queryParams["location"] = location;
        }

        // Easy Apply filter
        if (config.EasyApply)
        {
            queryParams["f_AL"] = "true";
        }

        // Sort by most recent
        queryParams["sortBy"] = "DD";

        return $"{LinkedInJobsSearchUrl}?{queryParams}";
    }
}
