using System.Web;
using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.Browser;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Services.Executors;

public class LinkedinConfigurationExecutor(
    IBrowserAutomation browser,
    ApplicationDbContext dbContext,
    IStructuredLogger<LinkedinConfigurationExecutor> logger) : IConfigurationExecutor
{
    private const string LinkedInJobsSearchUrl = "https://www.linkedin.com/jobs/search/";

    // LinkedIn selectors
    private const string JobListItemSelector = "li[data-occludable-job-id]";
    private const string JobCardLinkSelector = ".job-card-container__link";
    private const string JobTitleSelector = ".job-details-jobs-unified-top-card__job-title";
    private const string CompanySelector = ".job-details-jobs-unified-top-card__company-name";
    private const string EasyApplyButtonSelector = ".jobs-apply-button--top-card .jobs-apply-button";
    private const string PrimaryButtonSelector = ".artdeco-button--primary";
    private const string ModalSelector = ".jobs-easy-apply-modal";
    private const string SuccessModalSelector = "[id='post-apply-modal']";
    private const string DismissButtonSelector = ".artdeco-modal__dismiss";

    public async Task<ExecutionResult> ExecuteAsync(JobApplicationProcess process, CancellationToken cancellationToken)
    {
        var configuration = process.Configuration;

        try
        {
            var linkedinConfig = configuration.LinkedinConfiguration;
            if (linkedinConfig == null)
            {
                return new ExecutionResult(false, Error: "LinkedIn configuration not found");
            }

            var url = BuildSearchUrl(linkedinConfig);
            logger.LogInformationEvent("linkedin", "navigating_to_search",
                ("Url", url));

            await using var page = await browser.NewPageAsync(cancellationToken);
            await page.NavigateAsync(url, cancellationToken);

            // Wait for job list to load
            await page.WaitAsync(3000, cancellationToken);

            // Check if we have job results
            var jobCount = await page.CountAsync(JobListItemSelector, cancellationToken);
            logger.LogInformationEvent("linkedin", "jobs_found",
                ("JobCount", jobCount));

            if (jobCount == 0)
            {
                return new ExecutionResult(false, Error: "No jobs found for this search");
            }

            // Click first job card
            await page.ClickNthAsync(JobCardLinkSelector, 0, cancellationToken);
            await page.WaitAsync(2000, cancellationToken);

            // Get the current URL (contains the job ID)
            var jobUrl = await page.GetUrlAsync(cancellationToken);

            // Extract job title and company
            var jobTitle = await page.GetTextContentAsync(JobTitleSelector, cancellationToken);
            var company = await page.GetTextContentAsync(CompanySelector, cancellationToken);

            jobTitle = jobTitle?.Trim();
            company = company?.Trim();

            logger.LogInformationEvent("linkedin", "processing_job",
                ("JobTitle", jobTitle ?? "Unknown"),
                ("Company", company ?? "Unknown"),
                ("Url", jobUrl));

            // Click Easy Apply button (first one, there may be 2 on the page)
            var easyApplyCount = await page.CountAsync(EasyApplyButtonSelector, cancellationToken);
            if (easyApplyCount == 0)
            {
                logger.LogWarningEvent("linkedin", "no_easy_apply",
                    ("JobTitle", jobTitle ?? "Unknown"),
                    ("Company", company ?? "Unknown"));
                return new ExecutionResult(false, Error: "This job does not have Easy Apply");
            }

            await page.ClickNthAsync(EasyApplyButtonSelector, 0, cancellationToken);
            await page.WaitAsync(2000, cancellationToken);

            // Wait for modal to appear
            await page.WaitForSelectorAsync(ModalSelector, cancellationToken);

            // Check if first step is Contact Info and click Next
            var formText = await page.GetTextContentAsync(ModalSelector, cancellationToken);
            if (formText is not null && formText.Contains("Contact info", StringComparison.OrdinalIgnoreCase))
            {
                logger.LogInformationEvent("linkedin", "contact_info_step",
                    ("Action", "clicking_next"));
                await page.ClickAsync(PrimaryButtonSelector, cancellationToken);
                await page.WaitAsync(1500, cancellationToken);
            }

            // Check if application was sent (success modal appeared)
            await page.WaitAsync(2000, cancellationToken);
            var successModalVisible = await page.IsVisibleAsync(SuccessModalSelector, cancellationToken);

            if (successModalVisible)
            {
                // Compute hash and check if already applied
                var urlHash = AppliedJob.ComputeUrlHash(jobUrl);
                var alreadyApplied = await dbContext.AppliedJobs
                    .AnyAsync(aj => aj.UrlHash == urlHash, cancellationToken);

                if (alreadyApplied)
                {
                    logger.LogInformationEvent("linkedin", "job_already_applied",
                        ("JobTitle", jobTitle ?? "Unknown"),
                        ("Company", company ?? "Unknown"));
                    return new ExecutionResult(
                        true,
                        Message: $"Job already applied previously. URL: {jobUrl}");
                }

                // Save the applied job
                var appliedJob = new AppliedJob
                {
                    Url = jobUrl,
                    UrlHash = urlHash,
                    JobTitle = jobTitle,
                    Company = company,
                    Status = AppliedJobStatus.Applied,
                    JobApplicationProcessId = process.Id
                };
                dbContext.AppliedJobs.Add(appliedJob);
                await dbContext.SaveChangesAsync(cancellationToken);

                logger.LogInformationEvent("linkedin", "job_applied_successfully",
                    ("JobTitle", jobTitle ?? "Unknown"),
                    ("Company", company ?? "Unknown"),
                    ("Url", jobUrl));

                // Click Done/Dismiss to close the modal
                var dismissVisible = await page.IsVisibleAsync(DismissButtonSelector, cancellationToken);
                if (dismissVisible)
                {
                    await page.ClickAsync(DismissButtonSelector, cancellationToken);
                    await page.WaitAsync(1000, cancellationToken);
                }

                return new ExecutionResult(
                    true,
                    Message: $"Successfully applied to '{jobTitle}' at '{company}'");
            }

            return new ExecutionResult(
                true,
                Message: $"Easy Apply started for first job in configuration '{configuration.Name}'");
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, "linkedin", "application_error");
            return new ExecutionResult(false, Error: ex.Message);
        }
    }

    private static string BuildSearchUrl(LinkedinConfiguration config)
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
