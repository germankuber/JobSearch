using System.Web;
using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.Browser;
using JobSearch.Api.Services.Browser.Popups;
using JobSearch.Api.Services.Events;
using JobSearch.Api.Services.Linkedin;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Services.Executors;

public enum FormNavigationStatus
{
    Success,
    NeedsAnswers,
    ValidationError,
    ModalClosed,
    MaxStepsReached
}

public record FormNavigationResult(
    FormNavigationStatus Status,
    List<FormQuestion> ExtractedQuestions,
    List<ValidationErrorInfo> ValidationErrors = null!)
{
    public FormNavigationResult(FormNavigationStatus status, List<FormQuestion> questions)
        : this(status, questions, []) { }
};

public class LinkedinConfigurationExecutor(
    IBrowserAutomation browser,
    ApplicationDbContext dbContext,
    LinkedinPopupHandler popupHandler,
    LinkedinFormExtractor formExtractor,
    LinkedinFormFiller formFiller,
    IJobProcessingEventService eventService,
    IStructuredLogger<LinkedinConfigurationExecutor> logger) : IConfigurationExecutor
{
    private const string LinkedInJobsSearchUrl = "https://www.linkedin.com/jobs/search/";
    private const int MaxFormSteps = 10;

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

            // Use default of 2 if MaxNeedsAnswersBeforeStop is 0 (not configured)
            var maxNeedsAnswers = linkedinConfig.MaxNeedsAnswersBeforeStop > 0
                ? linkedinConfig.MaxNeedsAnswersBeforeStop
                : 2;
            var needsAnswersCount = 0;
            var appliedCount = 0;

            logger.LogInformationEvent("linkedin", "starting_execution",
                ("ConfigurationName", configuration.Name));

            // Publish process started event
            await eventService.PublishAsync(new JobProcessingEvent(
                JobProcessingEventType.ProcessStarted,
                process.Id,
                Message: $"Starting execution for {configuration.Name}"));

            await using var page = await browser.NewPageAsync(cancellationToken);

            logger.LogInformationEvent("linkedin", "browser_page_created");

            // First, process pending jobs from previous processes that now have answers
            PendingJobsResult pendingResult;
            try
            {
                pendingResult = await ProcessPendingJobsAsync(page, process, cancellationToken);
                logger.LogInformationEvent("linkedin", "pending_jobs_processed",
                    ("AppliedCount", pendingResult.AppliedCount),
                    ("StillNeedsAnswersCount", pendingResult.StillNeedsAnswersCount));
            }
            catch (Exception ex)
            {
                logger.LogErrorEvent(ex, "linkedin", "pending_jobs_query_error");
                // Continue with the search even if pending jobs query fails
                pendingResult = new PendingJobsResult(0, 0);
            }
            appliedCount += pendingResult.AppliedCount;
            needsAnswersCount += pendingResult.StillNeedsAnswersCount;

            if (needsAnswersCount >= maxNeedsAnswers)
            {
                logger.LogInformationEvent("linkedin", "stopping_max_needs_answers_reached",
                    ("NeedsAnswersCount", needsAnswersCount),
                    ("MaxNeedsAnswers", maxNeedsAnswers),
                    ("AppliedCount", appliedCount));

                return new ExecutionResult(
                    true,
                    NeedsAnswers: true,
                    Message: $"Stopped: {needsAnswersCount} jobs need answers (max: {maxNeedsAnswers}). Applied to {appliedCount} jobs.");
            }

            // Navigate to search
            var url = BuildSearchUrl(linkedinConfig);
            logger.LogInformationEvent("linkedin", "navigating_to_search",
                ("Url", url));

            await page.NavigateAsync(url, cancellationToken);
            await page.WaitAsync(3000, cancellationToken);

            // Process jobs with pagination
            var processedCount = 0;
            var skippedCount = 0;
            var currentPage = 1;
            const int maxPages = 10;

            while (needsAnswersCount < maxNeedsAnswers && currentPage <= maxPages)
            {
                // Get unprocessed jobs from current page
                var unprocessedJobs = await GetUnprocessedJobsAsync(page, cancellationToken);

                logger.LogInformationEvent("linkedin", "page_jobs_found",
                    ("Page", currentPage),
                    ("UnprocessedCount", unprocessedJobs.Count));

                if (unprocessedJobs.Count == 0 && currentPage == 1 && processedCount == 0)
                {
                    return new ExecutionResult(
                        appliedCount > 0,
                        Message: appliedCount > 0
                            ? $"Applied to {appliedCount} pending jobs. No new jobs found."
                            : null,
                        Error: appliedCount == 0 ? "No jobs found for this search" : null);
                }

                // Process each job by clicking on the card
                foreach (var job in unprocessedJobs)
                {
                    if (needsAnswersCount >= maxNeedsAnswers)
                    {
                        logger.LogInformationEvent("linkedin", "stopping_max_needs_answers_reached",
                            ("NeedsAnswersCount", needsAnswersCount),
                            ("MaxNeedsAnswers", maxNeedsAnswers),
                            ("AppliedCount", appliedCount));
                        break;
                    }

                    processedCount++;
                    logger.LogInformationEvent("linkedin", "clicking_job_card",
                        ("JobNumber", processedCount),
                        ("Index", job.Index),
                        ("JobId", job.JobId));

                    // Click on job card to load details in side panel
                    try
                    {
                        await page.ClickNthAsync(LinkedinSelectors.JobCardClickable, job.Index, cancellationToken);
                        await page.WaitAsync(1500, cancellationToken);

                        // Wait for detail panel to load
                        await page.WaitForSelectorAsync(LinkedinSelectors.JobDetailPanel, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarningEvent("linkedin", "job_card_click_failed",
                            ("Index", job.Index),
                            ("Error", ex.Message));

                        // Try to recover by re-navigating to search
                        logger.LogInformationEvent("linkedin", "recovering_search_page");
                        await page.NavigateAsync(url, cancellationToken);
                        await page.WaitAsync(3000, cancellationToken);
                        break; // Re-scan jobs on this page
                    }

                    // Get current URL after clicking (should have currentJobId)
                    var currentJobUrl = await page.GetUrlAsync(cancellationToken);

                    var jobResult = await ProcessCurrentJobAsync(page, process, currentJobUrl, cancellationToken);

                    switch (jobResult.Status)
                    {
                        case JobProcessStatus.Applied:
                            appliedCount++;
                            logger.LogInformationEvent("linkedin", "job_result_applied",
                                ("AppliedCount", appliedCount));
                            if (jobResult.AppliedJob != null)
                            {
                                await eventService.PublishAsync(new JobProcessingEvent(
                                    JobProcessingEventType.JobApplied,
                                    process.Id,
                                    AppliedJob: JobProcessingEvent.FromAppliedJob(jobResult.AppliedJob),
                                    TotalProcessed: processedCount,
                                    AppliedCount: appliedCount,
                                    NeedsAnswersCount: needsAnswersCount,
                                    SkippedCount: skippedCount));
                            }
                            break;
                        case JobProcessStatus.NeedsAnswers:
                            needsAnswersCount++;
                            logger.LogInformationEvent("linkedin", "job_result_needs_answers",
                                ("NeedsAnswersCount", needsAnswersCount),
                                ("MaxNeedsAnswers", maxNeedsAnswers));
                            if (jobResult.AppliedJob != null)
                            {
                                await eventService.PublishAsync(new JobProcessingEvent(
                                    JobProcessingEventType.JobNeedsAnswers,
                                    process.Id,
                                    AppliedJob: JobProcessingEvent.FromAppliedJob(jobResult.AppliedJob),
                                    TotalProcessed: processedCount,
                                    AppliedCount: appliedCount,
                                    NeedsAnswersCount: needsAnswersCount,
                                    SkippedCount: skippedCount));
                            }
                            break;
                        case JobProcessStatus.AlreadyApplied:
                            skippedCount++;
                            logger.LogInformationEvent("linkedin", "job_result_already_applied");
                            await eventService.PublishAsync(new JobProcessingEvent(
                                JobProcessingEventType.JobAlreadyApplied,
                                process.Id,
                                TotalProcessed: processedCount,
                                AppliedCount: appliedCount,
                                NeedsAnswersCount: needsAnswersCount,
                                SkippedCount: skippedCount,
                                Message: "Already applied to this job"));
                            break;
                        case JobProcessStatus.Skipped:
                            skippedCount++;
                            logger.LogInformationEvent("linkedin", "job_result_skipped",
                                ("Reason", jobResult.Message ?? "Unknown"));
                            await eventService.PublishAsync(new JobProcessingEvent(
                                JobProcessingEventType.JobSkipped,
                                process.Id,
                                TotalProcessed: processedCount,
                                AppliedCount: appliedCount,
                                NeedsAnswersCount: needsAnswersCount,
                                SkippedCount: skippedCount,
                                Message: jobResult.Message ?? "Unknown reason"));
                            break;
                        case JobProcessStatus.Error:
                            logger.LogWarningEvent("linkedin", "job_result_error",
                                ("Error", jobResult.Message ?? "Unknown"));
                            await eventService.PublishAsync(new JobProcessingEvent(
                                JobProcessingEventType.JobError,
                                process.Id,
                                TotalProcessed: processedCount,
                                AppliedCount: appliedCount,
                                NeedsAnswersCount: needsAnswersCount,
                                SkippedCount: skippedCount,
                                Error: jobResult.Message ?? "Unknown error"));
                            break;
                        case JobProcessStatus.DailyLimitReached:
                            logger.LogWarningEvent("linkedin", "daily_limit_reached_stopping",
                                ("AppliedCount", appliedCount),
                                ("ProcessedCount", processedCount));
                            await eventService.PublishAsync(new JobProcessingEvent(
                                JobProcessingEventType.ProcessCompleted,
                                process.Id,
                                TotalProcessed: processedCount,
                                AppliedCount: appliedCount,
                                NeedsAnswersCount: needsAnswersCount,
                                SkippedCount: skippedCount,
                                Message: "LinkedIn daily application limit reached. Try again tomorrow."));
                            return new ExecutionResult(
                                true,
                                Message: $"Daily limit reached. Applied to {appliedCount} jobs. Try again tomorrow.");
                    }

                    // Check if job list is still visible (modal might have broken the page)
                    var jobListVisible = await page.CountAsync(LinkedinSelectors.JobListItem, cancellationToken) > 0;
                    if (!jobListVisible)
                    {
                        logger.LogInformationEvent("linkedin", "job_list_lost_recovering");
                        await page.NavigateAsync(url, cancellationToken);
                        await page.WaitAsync(3000, cancellationToken);
                        break; // Re-scan jobs on this page
                    }

                    // Small wait between jobs
                    await page.WaitAsync(500, cancellationToken);
                }

                // Check if we should stop
                if (needsAnswersCount >= maxNeedsAnswers)
                    break;

                // Try to go to next page
                var nextButtonCount = await page.CountAsync(".jobs-search-pagination__button--next", cancellationToken);
                if (nextButtonCount == 0)
                {
                    logger.LogInformationEvent("linkedin", "no_more_pages",
                        ("CurrentPage", currentPage));
                    break;
                }

                logger.LogInformationEvent("linkedin", "going_to_next_page",
                    ("CurrentPage", currentPage),
                    ("NextPage", currentPage + 1));

                await page.ClickAsync(".jobs-search-pagination__button--next", cancellationToken);
                await page.WaitAsync(3000, cancellationToken);
                currentPage++;

                await eventService.PublishAsync(new JobProcessingEvent(
                    JobProcessingEventType.PageChanged,
                    process.Id,
                    CurrentPage: currentPage,
                    TotalProcessed: processedCount,
                    AppliedCount: appliedCount,
                    NeedsAnswersCount: needsAnswersCount,
                    SkippedCount: skippedCount,
                    Message: $"Moving to page {currentPage}"));
            }

            // Log final summary
            logger.LogInformationEvent("linkedin", "processing_complete",
                ("PagesProcessed", currentPage),
                ("ProcessedCount", processedCount),
                ("AppliedCount", appliedCount),
                ("NeedsAnswersCount", needsAnswersCount),
                ("SkippedCount", skippedCount),
                ("MaxNeedsAnswers", maxNeedsAnswers),
                ("StoppedDueToMaxNeedsAnswers", needsAnswersCount >= maxNeedsAnswers));

            if (needsAnswersCount >= maxNeedsAnswers)
            {
                await eventService.PublishAsync(new JobProcessingEvent(
                    JobProcessingEventType.ProcessCompleted,
                    process.Id,
                    TotalProcessed: processedCount,
                    AppliedCount: appliedCount,
                    NeedsAnswersCount: needsAnswersCount,
                    SkippedCount: skippedCount,
                    Message: $"Stopped: {needsAnswersCount} jobs need answers (max: {maxNeedsAnswers}). Applied to {appliedCount} jobs."));

                return new ExecutionResult(
                    true,
                    NeedsAnswers: true,
                    Message: $"Stopped: {needsAnswersCount} jobs need answers (max: {maxNeedsAnswers}). Applied to {appliedCount} jobs.");
            }

            await eventService.PublishAsync(new JobProcessingEvent(
                JobProcessingEventType.ProcessCompleted,
                process.Id,
                TotalProcessed: processedCount,
                AppliedCount: appliedCount,
                NeedsAnswersCount: needsAnswersCount,
                SkippedCount: skippedCount,
                Message: $"Process completed. Applied to {appliedCount} jobs across {currentPage} page(s)."));

            return new ExecutionResult(
                true,
                Message: $"Process completed. Applied to {appliedCount} jobs across {currentPage} page(s).");
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, "linkedin", "application_error");

            await eventService.PublishAsync(new JobProcessingEvent(
                JobProcessingEventType.ProcessCompleted,
                process.Id,
                Error: ex.Message));

            return new ExecutionResult(false, Error: ex.Message);
        }
    }

    private enum JobProcessStatus
    {
        Applied,
        NeedsAnswers,
        AlreadyApplied,
        Skipped,
        Error,
        DailyLimitReached
    }

    private record JobProcessResult(JobProcessStatus Status, AppliedJob? AppliedJob = null, string? Message = null);

    private record PendingJobsResult(int AppliedCount, int StillNeedsAnswersCount);

    private record UnprocessedJob(int Index, string JobId, string Url);

    /// <summary>
    /// Gets all unprocessed jobs from the search results page with their indices.
    /// </summary>
    private async Task<List<UnprocessedJob>> GetUnprocessedJobsAsync(
        BrowserPage page,
        CancellationToken cancellationToken)
    {
        // Get all job IDs from the page
        var jobIds = await page.GetAllAttributeValuesAsync(
            LinkedinSelectors.JobListItem,
            "data-occludable-job-id",
            cancellationToken);

        if (jobIds.Count == 0)
            return [];

        logger.LogInformationEvent("linkedin", "scanning_jobs_on_page",
            ("TotalJobs", jobIds.Count));

        // Build URLs for each job
        var currentUrl = await page.GetUrlAsync(cancellationToken);
        var baseUrl = currentUrl.Split('?')[0];
        var queryParams = currentUrl.Contains('?') ? currentUrl.Split('?')[1] : "";

        // Remove currentJobId from query params if present
        var paramsWithoutJobId = string.Join("&",
            queryParams.Split('&')
                .Where(p => !p.StartsWith("currentJobId=")));

        var jobUrls = jobIds.Select(jobId =>
            $"{baseUrl}?currentJobId={jobId}" +
            (string.IsNullOrEmpty(paramsWithoutJobId) ? "" : $"&{paramsWithoutJobId}"))
            .ToList();

        var jobUrlHashes = jobUrls.Select(AppliedJob.ComputeUrlHash).ToList();

        // Query DB for which jobs we've already processed (Applied or AlreadyApplied)
        var processedHashes = await dbContext.AppliedJobs
            .Where(aj => jobUrlHashes.Contains(aj.UrlHash))
            .Where(aj => aj.Status == AppliedJobStatus.Applied ||
                         aj.Status == AppliedJobStatus.AlreadyApplied)
            .Select(aj => aj.UrlHash)
            .ToHashSetAsync(cancellationToken);

        // Filter to unprocessed jobs only, keeping index
        var unprocessedJobs = new List<UnprocessedJob>();
        for (var i = 0; i < jobUrls.Count; i++)
        {
            if (!processedHashes.Contains(jobUrlHashes[i]))
            {
                unprocessedJobs.Add(new UnprocessedJob(i, jobIds[i], jobUrls[i]));
            }
        }

        logger.LogInformationEvent("linkedin", "unprocessed_jobs_filtered",
            ("TotalJobs", jobIds.Count),
            ("ProcessedCount", processedHashes.Count),
            ("UnprocessedCount", unprocessedJobs.Count));

        return unprocessedJobs;
    }

    private async Task<PendingJobsResult> ProcessPendingJobsAsync(
        BrowserPage page,
        JobApplicationProcess process,
        CancellationToken cancellationToken)
    {
        // Find jobs from previous processes that need answers and now have all answers
        // Must have at least one question AND all questions must be Answered or Skipped
        var pendingJobs = await dbContext.AppliedJobs
            .Include(aj => aj.AppliedJobQuestions)
                .ThenInclude(ajq => ajq.FormQuestion)
            .Where(aj => aj.Status == AppliedJobStatus.NeedsAnswers)
            .Where(aj => aj.AppliedJobQuestions.Count > 0) // Must have questions
            .Where(aj => aj.AppliedJobQuestions.All(q =>
                q.FormQuestion.Status == FormQuestionStatus.Answered ||
                q.FormQuestion.Status == FormQuestionStatus.Skipped))
            .ToListAsync(cancellationToken);

        logger.LogInformationEvent("linkedin", "pending_jobs_with_answers",
            ("Count", pendingJobs.Count));

        var appliedCount = 0;
        var stillNeedsAnswersCount = 0;

        foreach (var pendingJob in pendingJobs)
        {
            logger.LogInformationEvent("linkedin", "retrying_pending_job",
                ("JobTitle", pendingJob.JobTitle ?? "Unknown"),
                ("Company", pendingJob.Company ?? "Unknown"),
                ("Url", pendingJob.Url));

            // Navigate to the job
            await page.NavigateAsync(pendingJob.Url, cancellationToken);
            await page.WaitAsync(2000, cancellationToken);

            var result = await ProcessCurrentJobAsync(page, process, pendingJob.Url, cancellationToken);

            switch (result.Status)
            {
                case JobProcessStatus.Applied:
                    appliedCount++;
                    pendingJob.Status = AppliedJobStatus.Applied;
                    await dbContext.SaveChangesAsync(cancellationToken);
                    if (result.AppliedJob != null)
                    {
                        await eventService.PublishAsync(new JobProcessingEvent(
                            JobProcessingEventType.JobApplied,
                            process.Id,
                            AppliedJob: JobProcessingEvent.FromAppliedJob(result.AppliedJob),
                            AppliedCount: appliedCount,
                            NeedsAnswersCount: stillNeedsAnswersCount,
                            Message: "Pending job applied successfully"));
                    }
                    break;
                case JobProcessStatus.NeedsAnswers:
                    stillNeedsAnswersCount++;
                    if (result.AppliedJob != null)
                    {
                        await eventService.PublishAsync(new JobProcessingEvent(
                            JobProcessingEventType.JobNeedsAnswers,
                            process.Id,
                            AppliedJob: JobProcessingEvent.FromAppliedJob(result.AppliedJob),
                            AppliedCount: appliedCount,
                            NeedsAnswersCount: stillNeedsAnswersCount,
                            Message: "Job still needs answers"));
                    }
                    break;
                case JobProcessStatus.AlreadyApplied:
                    pendingJob.Status = AppliedJobStatus.AlreadyApplied;
                    await dbContext.SaveChangesAsync(cancellationToken);
                    await eventService.PublishAsync(new JobProcessingEvent(
                        JobProcessingEventType.JobAlreadyApplied,
                        process.Id,
                        AppliedCount: appliedCount,
                        NeedsAnswersCount: stillNeedsAnswersCount,
                        Message: "Already applied to this job"));
                    break;
            }

            await page.WaitAsync(1000, cancellationToken);
        }

        return new PendingJobsResult(appliedCount, stillNeedsAnswersCount);
    }

    private async Task<JobProcessResult> ProcessCurrentJobAsync(
        BrowserPage page,
        JobApplicationProcess process,
        string jobUrl,
        CancellationToken cancellationToken)
    {
        // FIRST: Check if already processed by URL hash - before any page interaction
        var urlHash = AppliedJob.ComputeUrlHash(jobUrl);
        var existingJob = await dbContext.AppliedJobs
            .FirstOrDefaultAsync(aj => aj.UrlHash == urlHash, cancellationToken);

        if (existingJob?.Status == AppliedJobStatus.Applied ||
            existingJob?.Status == AppliedJobStatus.AlreadyApplied)
        {
            logger.LogInformationEvent("linkedin", "job_already_processed_in_db",
                ("Url", jobUrl),
                ("Status", existingJob.Status.ToString()));
            return new JobProcessResult(JobProcessStatus.AlreadyApplied);
        }

        // Extract job title and company
        var jobTitle = await page.GetTextContentAsync(LinkedinSelectors.JobTitle, cancellationToken);
        var company = await page.GetTextContentAsync(LinkedinSelectors.Company, cancellationToken);

        jobTitle = jobTitle?.Trim();
        company = company?.Trim();

        logger.LogInformationEvent("linkedin", "processing_job",
            ("JobTitle", jobTitle ?? "Unknown"),
            ("Company", company ?? "Unknown"),
            ("Url", jobUrl));

        // Check if already applied on LinkedIn (shows "Applied X minutes ago")
        // Use CountAsync instead of IsVisibleAsync to avoid strict mode violations
        var alreadyAppliedCount = await page.CountAsync(LinkedinSelectors.AlreadyApplied, cancellationToken);
        if (alreadyAppliedCount > 0)
        {
            logger.LogInformationEvent("linkedin", "already_applied_on_linkedin",
                ("JobTitle", jobTitle ?? "Unknown"),
                ("Company", company ?? "Unknown"));

            if (existingJob == null)
            {
                var appliedJob = new AppliedJob
                {
                    Url = jobUrl,
                    UrlHash = urlHash,
                    JobTitle = jobTitle,
                    Company = company,
                    Status = AppliedJobStatus.AlreadyApplied,
                    JobApplicationProcessId = process.Id
                };
                dbContext.AppliedJobs.Add(appliedJob);
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            return new JobProcessResult(JobProcessStatus.AlreadyApplied);
        }

        // Check for daily limit reached (Easy Apply button disabled with error message)
        var dailyLimitReached = await page.CountAsync(LinkedinSelectors.EasyApplyButtonDisabled, cancellationToken) > 0;
        if (dailyLimitReached)
        {
            logger.LogWarningEvent("linkedin", "daily_limit_reached",
                ("JobTitle", jobTitle ?? "Unknown"),
                ("Company", company ?? "Unknown"));
            return new JobProcessResult(JobProcessStatus.DailyLimitReached, null, "LinkedIn daily application limit reached");
        }

        // Click Easy Apply button (first one, there may be 2 on the page)
        var easyApplyCount = await page.CountAsync(LinkedinSelectors.EasyApplyButton, cancellationToken);
        if (easyApplyCount == 0)
        {
            logger.LogWarningEvent("linkedin", "no_easy_apply",
                ("JobTitle", jobTitle ?? "Unknown"),
                ("Company", company ?? "Unknown"));
            return new JobProcessResult(JobProcessStatus.Skipped, null, "No Easy Apply button");
        }

        await page.ClickNthAsync(LinkedinSelectors.EasyApplyButton, 0, cancellationToken);
        await page.WaitAsync(2000, cancellationToken);

        // Handle any popups that may appear (e.g., Safety Reminder)
        await popupHandler.HandleAllPopupsAsync(page, cancellationToken: cancellationToken);

        // Wait for Easy Apply modal to appear
        await page.WaitForSelectorAsync(LinkedinSelectors.Modal, cancellationToken);

        // Navigate through form steps
        var formResult = await NavigateFormStepsAsync(page, jobTitle, company, cancellationToken);

        switch (formResult.Status)
        {
            case FormNavigationStatus.Success:
            {
                // Save or update the applied job
                var existingAppliedJob = await dbContext.AppliedJobs
                    .FirstOrDefaultAsync(aj => aj.UrlHash == urlHash, cancellationToken);

                AppliedJob savedJob;
                if (existingAppliedJob != null)
                {
                    existingAppliedJob.Status = AppliedJobStatus.Applied;
                    existingAppliedJob.AppliedAt = DateTime.UtcNow;
                    await dbContext.SaveChangesAsync(cancellationToken);
                    savedJob = existingAppliedJob;
                }
                else
                {
                    savedJob = new AppliedJob
                    {
                        Url = jobUrl,
                        UrlHash = urlHash,
                        JobTitle = jobTitle,
                        Company = company,
                        Status = AppliedJobStatus.Applied,
                        JobApplicationProcessId = process.Id
                    };
                    dbContext.AppliedJobs.Add(savedJob);
                    await dbContext.SaveChangesAsync(cancellationToken);
                }

                logger.LogInformationEvent("linkedin", "job_applied_successfully",
                    ("JobTitle", jobTitle ?? "Unknown"),
                    ("Company", company ?? "Unknown"),
                    ("Url", jobUrl));

                // Close the success modal
                var urlBeforeClose = await page.GetUrlAsync(cancellationToken);
                logger.LogInformationEvent("linkedin", "success_closing_modal",
                    ("JobTitle", jobTitle ?? "Unknown"),
                    ("UrlBefore", urlBeforeClose));

                // Check for dismiss button on success modal
                var dismissVisible = await page.IsVisibleAsync(LinkedinSelectors.DismissButton, cancellationToken);
                logger.LogInformationEvent("linkedin", "success_dismiss_visibility",
                    ("JobTitle", jobTitle ?? "Unknown"),
                    ("DismissVisible", dismissVisible),
                    ("DismissSelector", LinkedinSelectors.DismissButton));

                if (dismissVisible)
                {
                    logger.LogInformationEvent("linkedin", "success_clicking_dismiss",
                        ("JobTitle", jobTitle ?? "Unknown"));

                    await page.ClickAsync(LinkedinSelectors.DismissButton, cancellationToken);

                    logger.LogInformationEvent("linkedin", "success_dismiss_clicked",
                        ("JobTitle", jobTitle ?? "Unknown"));

                    await page.WaitAsync(1000, cancellationToken);

                    var urlAfterDismiss = await page.GetUrlAsync(cancellationToken);
                    var modalStillVisible = await page.IsVisibleAsync(LinkedinSelectors.Modal, cancellationToken);
                    var successModalStillVisible = await page.IsVisibleAsync(LinkedinSelectors.SuccessModal, cancellationToken);

                    logger.LogInformationEvent("linkedin", "success_after_dismiss",
                        ("JobTitle", jobTitle ?? "Unknown"),
                        ("UrlBefore", urlBeforeClose),
                        ("UrlAfter", urlAfterDismiss),
                        ("UrlChanged", urlBeforeClose != urlAfterDismiss),
                        ("ModalStillVisible", modalStillVisible),
                        ("SuccessModalStillVisible", successModalStillVisible));

                    // Handle any popups that might appear after closing success modal
                    await popupHandler.HandleAllPopupsAsync(page, cancellationToken: cancellationToken);

                    await page.WaitAsync(500, cancellationToken);

                    var urlFinal = await page.GetUrlAsync(cancellationToken);
                    logger.LogInformationEvent("linkedin", "success_modal_closed_final",
                        ("JobTitle", jobTitle ?? "Unknown"),
                        ("UrlBefore", urlBeforeClose),
                        ("UrlFinal", urlFinal),
                        ("UrlChanged", urlBeforeClose != urlFinal));
                }
                else
                {
                    logger.LogWarningEvent("linkedin", "success_dismiss_not_found",
                        ("JobTitle", jobTitle ?? "Unknown"));
                }

                return new JobProcessResult(JobProcessStatus.Applied, savedJob);
            }

            case FormNavigationStatus.NeedsAnswers:
            {
                // Get or create the applied job
                var appliedJob = await dbContext.AppliedJobs
                    .FirstOrDefaultAsync(aj => aj.UrlHash == urlHash, cancellationToken);

                if (appliedJob == null)
                {
                    appliedJob = new AppliedJob
                    {
                        Url = jobUrl,
                        UrlHash = urlHash,
                        JobTitle = jobTitle,
                        Company = company,
                        Status = AppliedJobStatus.NeedsAnswers,
                        JobApplicationProcessId = process.Id
                    };
                    dbContext.AppliedJobs.Add(appliedJob);
                    await dbContext.SaveChangesAsync(cancellationToken);
                }
                else
                {
                    appliedJob.Status = AppliedJobStatus.NeedsAnswers;
                    await dbContext.SaveChangesAsync(cancellationToken);
                }

                // Save questions and link them to the applied job
                foreach (var question in formResult.ExtractedQuestions)
                {
                    // Get or create the FormQuestion
                    var existingQuestion = await dbContext.FormQuestions
                        .FirstOrDefaultAsync(q => q.QuestionHash == question.QuestionHash, cancellationToken);

                    if (existingQuestion == null)
                    {
                        dbContext.FormQuestions.Add(question);
                        await dbContext.SaveChangesAsync(cancellationToken);
                        existingQuestion = question;

                        logger.LogInformationEvent("linkedin", "saved_new_question",
                            ("QuestionText", question.QuestionText),
                            ("FieldType", question.FieldType.ToString()));
                    }

                    // Link question to applied job if not already linked
                    var linkExists = await dbContext.AppliedJobQuestions
                        .AnyAsync(ajq => ajq.AppliedJobId == appliedJob.Id &&
                                         ajq.FormQuestionId == existingQuestion.Id, cancellationToken);

                    if (!linkExists)
                    {
                        var appliedJobQuestion = new AppliedJobQuestion
                        {
                            AppliedJobId = appliedJob.Id,
                            FormQuestionId = existingQuestion.Id
                        };
                        dbContext.AppliedJobQuestions.Add(appliedJobQuestion);
                    }
                }

                await dbContext.SaveChangesAsync(cancellationToken);

                logger.LogWarningEvent("linkedin", "job_needs_answers",
                    ("JobTitle", jobTitle ?? "Unknown"),
                    ("Company", company ?? "Unknown"),
                    ("Url", jobUrl),
                    ("QuestionsCount", formResult.ExtractedQuestions.Count));

                // Close the modal
                logger.LogInformationEvent("linkedin", "checking_dismiss_button",
                    ("JobTitle", jobTitle ?? "Unknown"),
                    ("DismissSelector", LinkedinSelectors.DismissButton));

                var dismissVisible = await page.IsVisibleAsync(LinkedinSelectors.DismissButton, cancellationToken);

                logger.LogInformationEvent("linkedin", "dismiss_button_visibility",
                    ("JobTitle", jobTitle ?? "Unknown"),
                    ("DismissVisible", dismissVisible));

                if (dismissVisible)
                {
                    var urlBefore = await page.GetUrlAsync(cancellationToken);
                    logger.LogInformationEvent("linkedin", "closing_modal_needs_answers",
                        ("JobTitle", jobTitle ?? "Unknown"),
                        ("UrlBefore", urlBefore));

                    logger.LogInformationEvent("linkedin", "clicking_dismiss_button",
                        ("JobTitle", jobTitle ?? "Unknown"));

                    await page.ClickAsync(LinkedinSelectors.DismissButton, cancellationToken);

                    logger.LogInformationEvent("linkedin", "dismiss_button_clicked",
                        ("JobTitle", jobTitle ?? "Unknown"));

                    await page.WaitAsync(1500, cancellationToken);

                    var urlAfterDismiss = await page.GetUrlAsync(cancellationToken);
                    logger.LogInformationEvent("linkedin", "after_dismiss_wait",
                        ("JobTitle", jobTitle ?? "Unknown"),
                        ("UrlAfterDismiss", urlAfterDismiss),
                        ("UrlChanged", urlBefore != urlAfterDismiss));

                    // Check if modal is still visible
                    var modalStillVisible = await page.IsVisibleAsync(LinkedinSelectors.Modal, cancellationToken);
                    logger.LogInformationEvent("linkedin", "modal_visibility_after_dismiss",
                        ("JobTitle", jobTitle ?? "Unknown"),
                        ("ModalStillVisible", modalStillVisible));

                    // Handle "Save this application?" popup - click Discard
                    logger.LogInformationEvent("linkedin", "handling_save_popup",
                        ("JobTitle", jobTitle ?? "Unknown"));

                    await popupHandler.HandleAllPopupsAsync(page, cancellationToken: cancellationToken);

                    logger.LogInformationEvent("linkedin", "save_popup_handled",
                        ("JobTitle", jobTitle ?? "Unknown"));

                    // Wait for LinkedIn to process the discard
                    await page.WaitAsync(2000, cancellationToken);

                    var urlAfter = await page.GetUrlAsync(cancellationToken);
                    var modalVisibleFinal = await page.IsVisibleAsync(LinkedinSelectors.Modal, cancellationToken);

                    logger.LogInformationEvent("linkedin", "modal_closed_needs_answers",
                        ("JobTitle", jobTitle ?? "Unknown"),
                        ("UrlBefore", urlBefore),
                        ("UrlAfterDismiss", urlAfterDismiss),
                        ("UrlAfter", urlAfter),
                        ("UrlChanged", urlBefore != urlAfter),
                        ("ModalVisibleFinal", modalVisibleFinal));
                }
                else
                {
                    logger.LogWarningEvent("linkedin", "dismiss_button_not_found",
                        ("JobTitle", jobTitle ?? "Unknown"));
                }

                return new JobProcessResult(JobProcessStatus.NeedsAnswers, appliedJob);
            }

            case FormNavigationStatus.ValidationError:
            {
                // Update questions that have validation errors with AnswerInvalid status
                foreach (var error in formResult.ValidationErrors)
                {
                    var question = await dbContext.FormQuestions
                        .FirstOrDefaultAsync(q => q.QuestionHash == error.QuestionHash, cancellationToken);

                    if (question != null)
                    {
                        question.Status = FormQuestionStatus.AnswerInvalid;
                        question.ValidationError = error.ErrorMessage;
                        await dbContext.SaveChangesAsync(cancellationToken);

                        logger.LogWarningEvent("linkedin", "answer_marked_invalid",
                            ("QuestionText", error.QuestionText),
                            ("ErrorMessage", error.ErrorMessage));
                    }
                }

                // Get or create the applied job (same as NeedsAnswers)
                var appliedJob = await dbContext.AppliedJobs
                    .FirstOrDefaultAsync(aj => aj.UrlHash == urlHash, cancellationToken);

                if (appliedJob == null)
                {
                    appliedJob = new AppliedJob
                    {
                        Url = jobUrl,
                        UrlHash = urlHash,
                        JobTitle = jobTitle,
                        Company = company,
                        Status = AppliedJobStatus.NeedsAnswers,
                        JobApplicationProcessId = process.Id
                    };
                    dbContext.AppliedJobs.Add(appliedJob);
                    await dbContext.SaveChangesAsync(cancellationToken);
                }

                logger.LogWarningEvent("linkedin", "job_has_validation_errors",
                    ("JobTitle", jobTitle ?? "Unknown"),
                    ("Company", company ?? "Unknown"),
                    ("Url", jobUrl),
                    ("ValidationErrorsCount", formResult.ValidationErrors.Count));

                // Close the modal
                var dismissVisible = await page.IsVisibleAsync(LinkedinSelectors.DismissButton, cancellationToken);
                if (dismissVisible)
                {
                    await page.ClickAsync(LinkedinSelectors.DismissButton, cancellationToken);
                    await page.WaitAsync(1500, cancellationToken);
                    await popupHandler.HandleAllPopupsAsync(page, cancellationToken: cancellationToken);
                    await page.WaitAsync(2000, cancellationToken);
                }

                return new JobProcessResult(JobProcessStatus.NeedsAnswers, appliedJob);
            }

            case FormNavigationStatus.ModalClosed:
                return new JobProcessResult(JobProcessStatus.Error, null, "Modal closed unexpectedly");

            case FormNavigationStatus.MaxStepsReached:
            default:
                return new JobProcessResult(JobProcessStatus.Error, null, "Max form steps reached");
        }
    }

    private async Task<FormNavigationResult> NavigateFormStepsAsync(
        BrowserPage page,
        string? jobTitle,
        string? company,
        CancellationToken cancellationToken)
    {
        for (var step = 0; step < MaxFormSteps; step++)
        {
            await page.WaitAsync(1500, cancellationToken);

            // Check if success modal appeared (application sent)
            var successVisible = await page.IsVisibleAsync(LinkedinSelectors.SuccessModal, cancellationToken);
            if (successVisible)
            {
                logger.LogInformationEvent("linkedin", "application_submitted",
                    ("JobTitle", jobTitle ?? "Unknown"),
                    ("Company", company ?? "Unknown"),
                    ("Steps", step));
                return new FormNavigationResult(FormNavigationStatus.Success, []);
            }

            // Check if modal is still open
            var modalVisible = await page.IsVisibleAsync(LinkedinSelectors.Modal, cancellationToken);
            if (!modalVisible)
            {
                logger.LogWarningEvent("linkedin", "modal_closed_unexpectedly",
                    ("Step", step));
                return new FormNavigationResult(FormNavigationStatus.ModalClosed, []);
            }

            // Get current step info from modal
            var modalText = await page.GetTextContentAsync(LinkedinSelectors.Modal, cancellationToken);
            var stepInfo = GetStepInfo(modalText);

            logger.LogInformationEvent("linkedin", "form_step",
                ("Step", step + 1),
                ("StepType", stepInfo),
                ("JobTitle", jobTitle ?? "Unknown"));

            // IMPORTANT: Before clicking any navigation button, check if there are form questions
            // If there are questions we don't have answers for, stop and save them
            var formElementCount = await page.CountAsync(LinkedinSelectors.FormElement, cancellationToken);
            if (formElementCount > 0)
            {
                logger.LogInformationEvent("linkedin", "checking_form_questions",
                    ("Step", step + 1),
                    ("FormElementCount", formElementCount));

                // Extract all questions on this step
                var questionsOnPage = await formExtractor.ExtractFormQuestionsAsync(page, cancellationToken);

                if (questionsOnPage.Count > 0)
                {
                    // Check which questions we have answers for in the database (Answered status)
                    // Skipped questions are also considered "handled" - we just won't fill them
                    var questionHashes = questionsOnPage.Select(q => q.QuestionHash).ToList();
                    var dbQuestions = await dbContext.FormQuestions
                        .Where(q => questionHashes.Contains(q.QuestionHash))
                        .ToListAsync(cancellationToken);

                    var answeredQuestions = dbQuestions
                        .Where(q => q.Status == FormQuestionStatus.Answered && q.Answer != null)
                        .ToDictionary(q => q.QuestionHash, q => q.Answer!);

                    var handledHashes = dbQuestions
                        .Where(q => q.Status == FormQuestionStatus.Answered || q.Status == FormQuestionStatus.Skipped)
                        .Select(q => q.QuestionHash)
                        .ToHashSet();

                    var unansweredQuestions = questionsOnPage
                        .Where(q => !handledHashes.Contains(q.QuestionHash))
                        .ToList();

                    if (unansweredQuestions.Count > 0)
                    {
                        // We don't have answers for all questions - stop here
                        logger.LogWarningEvent("linkedin", "missing_answers_for_questions",
                            ("Step", step + 1),
                            ("TotalQuestions", questionsOnPage.Count),
                            ("UnansweredCount", unansweredQuestions.Count),
                            ("JobTitle", jobTitle ?? "Unknown"));

                        return new FormNavigationResult(FormNavigationStatus.NeedsAnswers, unansweredQuestions);
                    }

                    // We have answers for all questions - fill them in
                    logger.LogInformationEvent("linkedin", "filling_form_answers",
                        ("Step", step + 1),
                        ("QuestionsCount", questionsOnPage.Count));

                    await formFiller.FillFormAnswersAsync(page, questionsOnPage, answeredQuestions, cancellationToken);
                }
            }

            // Try to click Submit button first (final step)
            var submitVisible = await page.IsVisibleAsync(LinkedinSelectors.SubmitButton, cancellationToken);
            if (submitVisible)
            {
                logger.LogInformationEvent("linkedin", "clicking_submit",
                    ("JobTitle", jobTitle ?? "Unknown"));
                await page.ClickAsync(LinkedinSelectors.SubmitButton, cancellationToken);
                await page.WaitAsync(2000, cancellationToken);

                // Check for validation errors after submit
                var hasError = await page.IsVisibleAsync(LinkedinSelectors.FormError, cancellationToken);
                if (hasError)
                {
                    logger.LogWarningEvent("linkedin", "validation_error_on_submit",
                        ("JobTitle", jobTitle ?? "Unknown"));
                    var validationErrors = await formExtractor.ExtractValidationErrorsAsync(page, cancellationToken);
                    var questions = await formExtractor.ExtractFormQuestionsAsync(page, cancellationToken);
                    return new FormNavigationResult(FormNavigationStatus.ValidationError, questions, validationErrors);
                }
                continue;
            }

            // Try Review button
            var reviewVisible = await page.IsVisibleAsync(LinkedinSelectors.ReviewButton, cancellationToken);
            if (reviewVisible)
            {
                logger.LogInformationEvent("linkedin", "clicking_review",
                    ("JobTitle", jobTitle ?? "Unknown"));
                await page.ClickAsync(LinkedinSelectors.ReviewButton, cancellationToken);
                await page.WaitAsync(1500, cancellationToken);

                // Check for validation errors after clicking review
                var hasErrorAfterReview = await page.IsVisibleAsync(LinkedinSelectors.FormError, cancellationToken);
                if (hasErrorAfterReview)
                {
                    logger.LogWarningEvent("linkedin", "validation_error_after_review",
                        ("JobTitle", jobTitle ?? "Unknown"));

                    var validationErrors = await formExtractor.ExtractValidationErrorsAsync(page, cancellationToken);
                    var questions = await formExtractor.ExtractFormQuestionsAsync(page, cancellationToken);
                    return new FormNavigationResult(FormNavigationStatus.ValidationError, questions, validationErrors);
                }
                continue;
            }

            // Try Next button
            var nextVisible = await page.IsVisibleAsync(LinkedinSelectors.NextButton, cancellationToken);
            if (nextVisible)
            {
                logger.LogInformationEvent("linkedin", "clicking_next",
                    ("Step", step + 1),
                    ("StepType", stepInfo));
                await page.ClickAsync(LinkedinSelectors.NextButton, cancellationToken);
                await page.WaitAsync(1500, cancellationToken);

                // Check for validation errors after clicking next
                var hasError = await page.IsVisibleAsync(LinkedinSelectors.FormError, cancellationToken);
                if (hasError)
                {
                    logger.LogWarningEvent("linkedin", "validation_error_after_next",
                        ("Step", step + 1),
                        ("StepType", stepInfo),
                        ("JobTitle", jobTitle ?? "Unknown"));

                    // Extract validation errors and questions
                    var validationErrors = await formExtractor.ExtractValidationErrorsAsync(page, cancellationToken);
                    var questions = await formExtractor.ExtractFormQuestionsAsync(page, cancellationToken);
                    return new FormNavigationResult(FormNavigationStatus.ValidationError, questions, validationErrors);
                }
                continue;
            }

            // No button found, something unexpected
            logger.LogWarningEvent("linkedin", "no_navigation_button_found",
                ("Step", step),
                ("ModalText", modalText?[..Math.Min(200, modalText?.Length ?? 0)] ?? ""));
            break;
        }

        // Check one more time for success
        await page.WaitAsync(2000, cancellationToken);
        var finalSuccess = await page.IsVisibleAsync(LinkedinSelectors.SuccessModal, cancellationToken);
        return finalSuccess
            ? new FormNavigationResult(FormNavigationStatus.Success, [])
            : new FormNavigationResult(FormNavigationStatus.MaxStepsReached, []);
    }

    private static string GetStepInfo(string? modalText)
    {
        if (string.IsNullOrEmpty(modalText)) return "unknown";

        var lowerText = modalText.ToLowerInvariant();

        if (lowerText.Contains("contact info")) return "contact_info";
        if (lowerText.Contains("resume")) return "resume";
        if (lowerText.Contains("additional question")) return "additional_questions";
        if (lowerText.Contains("work experience")) return "work_experience";
        if (lowerText.Contains("education")) return "education";
        if (lowerText.Contains("review")) return "review";
        if (lowerText.Contains("submit")) return "submit";

        return "other";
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
