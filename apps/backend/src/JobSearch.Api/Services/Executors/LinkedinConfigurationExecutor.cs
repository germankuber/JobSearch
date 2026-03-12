using System.Web;
using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.Browser;
using JobSearch.Api.Services.Browser.Popups;
using JobSearch.Api.Services.Linkedin;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Services.Executors;

public enum FormNavigationStatus
{
    Success,
    NeedsAnswers,
    ModalClosed,
    MaxStepsReached
}

public record FormNavigationResult(
    FormNavigationStatus Status,
    List<FormQuestion> ExtractedQuestions);

public class LinkedinConfigurationExecutor(
    IBrowserAutomation browser,
    ApplicationDbContext dbContext,
    LinkedinPopupHandler popupHandler,
    LinkedinFormExtractor formExtractor,
    LinkedinFormFiller formFiller,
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

            // Check if we have job results
            var jobCount = await page.CountAsync(LinkedinSelectors.JobListItem, cancellationToken);
            logger.LogInformationEvent("linkedin", "jobs_found",
                ("JobCount", jobCount));

            if (jobCount == 0)
            {
                return new ExecutionResult(
                    appliedCount > 0,
                    Message: appliedCount > 0
                        ? $"Applied to {appliedCount} pending jobs. No new jobs found."
                        : null,
                    Error: appliedCount == 0 ? "No jobs found for this search" : null);
            }

            // Process jobs in the search results with pagination
            var currentPage = 1;
            const int maxPages = 10; // Limit to prevent infinite loops

            while (needsAnswersCount < maxNeedsAnswers && currentPage <= maxPages)
            {
                logger.LogInformationEvent("linkedin", "processing_page",
                    ("Page", currentPage),
                    ("JobCount", jobCount));

                // Process all jobs on current page
                for (var jobIndex = 0; jobIndex < jobCount && needsAnswersCount < maxNeedsAnswers; jobIndex++)
            {
                var jobResult = await ProcessJobAtIndexAsync(page, jobIndex, process, cancellationToken);

                switch (jobResult.Status)
                {
                    case JobProcessStatus.Applied:
                        appliedCount++;
                        break;
                    case JobProcessStatus.NeedsAnswers:
                        needsAnswersCount++;
                        if (needsAnswersCount >= maxNeedsAnswers)
                        {
                            logger.LogInformationEvent("linkedin", "stopping_max_needs_answers_reached",
                                ("NeedsAnswersCount", needsAnswersCount),
                                ("MaxNeedsAnswers", maxNeedsAnswers),
                                ("AppliedCount", appliedCount));
                        }
                        break;
                    case JobProcessStatus.AlreadyApplied:
                    case JobProcessStatus.Skipped:
                    case JobProcessStatus.Error:
                        // Continue to next job
                        break;
                }

                // Wait between jobs
                await page.WaitAsync(1000, cancellationToken);

                // After processing, ensure the job list is visible before continuing
                // First, wait for any modal to close
                var modalVisible = await page.IsVisibleAsync(LinkedinSelectors.Modal, cancellationToken);
                if (modalVisible)
                {
                    logger.LogInformationEvent("linkedin", "waiting_for_modal_to_close",
                        ("JobIndex", jobIndex));
                    await page.WaitAsync(2000, cancellationToken);
                }

                // Check if job list is visible
                var currentJobCount = await page.CountAsync(LinkedinSelectors.JobListItem, cancellationToken);

                if (currentJobCount == 0)
                {
                    // Wait a bit more - LinkedIn might be updating the page
                    logger.LogInformationEvent("linkedin", "job_list_not_visible_waiting",
                        ("JobIndex", jobIndex),
                        ("Status", jobResult.Status.ToString()));

                    await page.WaitAsync(2000, cancellationToken);
                    currentJobCount = await page.CountAsync(LinkedinSelectors.JobListItem, cancellationToken);
                }

                if (currentJobCount == 0)
                {
                    // Still no job list - try scrolling to top to trigger re-render
                    logger.LogInformationEvent("linkedin", "job_list_still_not_visible_scrolling",
                        ("JobIndex", jobIndex));

                    await page.EvaluateAsync("window.scrollTo(0, 0)", cancellationToken);
                    await page.WaitAsync(1500, cancellationToken);
                    currentJobCount = await page.CountAsync(LinkedinSelectors.JobListItem, cancellationToken);
                }

                if (currentJobCount == 0)
                {
                    // Last resort: re-navigate to search results
                    logger.LogWarningEvent("linkedin", "job_list_lost_must_re_navigate",
                        ("JobIndex", jobIndex),
                        ("Status", jobResult.Status.ToString()));

                    await page.NavigateAsync(url, cancellationToken);
                    await page.WaitAsync(3000, cancellationToken);

                    jobCount = await page.CountAsync(LinkedinSelectors.JobListItem, cancellationToken);
                    logger.LogInformationEvent("linkedin", "re_navigated_to_search",
                        ("NewJobCount", jobCount));
                }
                else
                {
                    logger.LogInformationEvent("linkedin", "job_list_ready_for_next",
                        ("JobIndex", jobIndex),
                        ("CurrentJobCount", currentJobCount));
                }
                } // End of for loop (jobs on current page)

                // Check if we should stop
                if (needsAnswersCount >= maxNeedsAnswers)
                {
                    logger.LogInformationEvent("linkedin", "stopping_max_needs_answers_in_pagination",
                        ("NeedsAnswersCount", needsAnswersCount),
                        ("Page", currentPage));
                    break;
                }

                // Try to go to next page
                var hasNextPage = await page.IsVisibleAsync(LinkedinSelectors.PaginationNextButton, cancellationToken);

                if (!hasNextPage)
                {
                    logger.LogInformationEvent("linkedin", "no_more_pages",
                        ("CurrentPage", currentPage),
                        ("AppliedCount", appliedCount));
                    break;
                }

                logger.LogInformationEvent("linkedin", "navigating_to_next_page",
                    ("CurrentPage", currentPage),
                    ("NextPage", currentPage + 1));

                await page.ClickAsync(LinkedinSelectors.PaginationNextButton, cancellationToken);
                await page.WaitAsync(3000, cancellationToken);

                currentPage++;

                // Update job count for new page
                jobCount = await page.CountAsync(LinkedinSelectors.JobListItem, cancellationToken);
                logger.LogInformationEvent("linkedin", "new_page_loaded",
                    ("Page", currentPage),
                    ("JobCount", jobCount));

                if (jobCount == 0)
                {
                    logger.LogWarningEvent("linkedin", "empty_page",
                        ("Page", currentPage));
                    break;
                }
            } // End of while loop (pagination)

            if (needsAnswersCount >= maxNeedsAnswers)
            {
                return new ExecutionResult(
                    true,
                    NeedsAnswers: true,
                    Message: $"Stopped: {needsAnswersCount} jobs need answers (max: {maxNeedsAnswers}). Applied to {appliedCount} jobs. Processed {currentPage} page(s).");
            }

            return new ExecutionResult(
                true,
                Message: $"Process completed. Applied to {appliedCount} jobs. Processed {currentPage} page(s).");
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, "linkedin", "application_error");
            return new ExecutionResult(false, Error: ex.Message);
        }
    }

    private enum JobProcessStatus
    {
        Applied,
        NeedsAnswers,
        AlreadyApplied,
        Skipped,
        Error
    }

    private record JobProcessResult(JobProcessStatus Status, string? Message = null);

    private record PendingJobsResult(int AppliedCount, int StillNeedsAnswersCount);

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
                    break;
                case JobProcessStatus.NeedsAnswers:
                    stillNeedsAnswersCount++;
                    break;
                case JobProcessStatus.AlreadyApplied:
                    pendingJob.Status = AppliedJobStatus.AlreadyApplied;
                    await dbContext.SaveChangesAsync(cancellationToken);
                    break;
            }

            await page.WaitAsync(1000, cancellationToken);
        }

        return new PendingJobsResult(appliedCount, stillNeedsAnswersCount);
    }

    private async Task<JobProcessResult> ProcessJobAtIndexAsync(
        BrowserPage page,
        int jobIndex,
        JobApplicationProcess process,
        CancellationToken cancellationToken)
    {
        try
        {
            // Click job card at index
            await page.ClickNthAsync(LinkedinSelectors.JobCardLink, jobIndex, cancellationToken);
            await page.WaitAsync(2000, cancellationToken);

            var jobUrl = await page.GetUrlAsync(cancellationToken);
            return await ProcessCurrentJobAsync(page, process, jobUrl, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent("linkedin", "error_processing_job_at_index",
                ("Index", jobIndex),
                ("Error", ex.Message));
            return new JobProcessResult(JobProcessStatus.Error, ex.Message);
        }
    }

    private async Task<JobProcessResult> ProcessCurrentJobAsync(
        BrowserPage page,
        JobApplicationProcess process,
        string jobUrl,
        CancellationToken cancellationToken)
    {
        // Extract job title and company
        var jobTitle = await page.GetTextContentAsync(LinkedinSelectors.JobTitle, cancellationToken);
        var company = await page.GetTextContentAsync(LinkedinSelectors.Company, cancellationToken);

        jobTitle = jobTitle?.Trim();
        company = company?.Trim();

        logger.LogInformationEvent("linkedin", "processing_job",
            ("JobTitle", jobTitle ?? "Unknown"),
            ("Company", company ?? "Unknown"),
            ("Url", jobUrl));

        // Compute hash once for the job URL
        var urlHash = AppliedJob.ComputeUrlHash(jobUrl);

        // Check if already applied in our DB
        var existingJob = await dbContext.AppliedJobs
            .FirstOrDefaultAsync(aj => aj.UrlHash == urlHash, cancellationToken);

        if (existingJob?.Status == AppliedJobStatus.Applied)
        {
            logger.LogInformationEvent("linkedin", "job_already_applied_in_db",
                ("JobTitle", jobTitle ?? "Unknown"));
            return new JobProcessResult(JobProcessStatus.AlreadyApplied);
        }

        // Check if already applied on LinkedIn (shows "Applied X minutes ago")
        var alreadyAppliedOnLinkedin = await page.IsVisibleAsync(LinkedinSelectors.AlreadyApplied, cancellationToken);
        if (alreadyAppliedOnLinkedin)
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

        // Click Easy Apply button (first one, there may be 2 on the page)
        var easyApplyCount = await page.CountAsync(LinkedinSelectors.EasyApplyButton, cancellationToken);
        if (easyApplyCount == 0)
        {
            logger.LogWarningEvent("linkedin", "no_easy_apply",
                ("JobTitle", jobTitle ?? "Unknown"),
                ("Company", company ?? "Unknown"));
            return new JobProcessResult(JobProcessStatus.Skipped, "No Easy Apply button");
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

                if (existingAppliedJob != null)
                {
                    existingAppliedJob.Status = AppliedJobStatus.Applied;
                    await dbContext.SaveChangesAsync(cancellationToken);
                }
                else
                {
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

                return new JobProcessResult(JobProcessStatus.Applied);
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

                return new JobProcessResult(JobProcessStatus.NeedsAnswers);
            }

            case FormNavigationStatus.ModalClosed:
                return new JobProcessResult(JobProcessStatus.Error, "Modal closed unexpectedly");

            case FormNavigationStatus.MaxStepsReached:
            default:
                return new JobProcessResult(JobProcessStatus.Error, "Max form steps reached");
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
                    var questions = await formExtractor.ExtractFormQuestionsAsync(page, cancellationToken);
                    return new FormNavigationResult(FormNavigationStatus.NeedsAnswers, questions);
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

                    // Extract unanswered questions
                    var questions = await formExtractor.ExtractFormQuestionsAsync(page, cancellationToken);
                    return new FormNavigationResult(FormNavigationStatus.NeedsAnswers, questions);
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
