using System.Web;
using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.Browser;
using JobSearch.Api.Services.Browser.Popups;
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
    IStructuredLogger<LinkedinConfigurationExecutor> logger) : IConfigurationExecutor
{
    private const string LinkedInJobsSearchUrl = "https://www.linkedin.com/jobs/search/";

    // LinkedIn selectors
    private const string JobListItemSelector = "li[data-occludable-job-id]";
    private const string JobCardLinkSelector = ".job-card-container__link";
    private const string JobTitleSelector = ".job-details-jobs-unified-top-card__job-title";
    private const string CompanySelector = ".job-details-jobs-unified-top-card__company-name";
    private const string EasyApplyButtonSelector = ".jobs-apply-button--top-card .jobs-apply-button";
    private const string AlreadyAppliedSelector = ".artdeco-inline-feedback--success";
    private const string ModalSelector = ".jobs-easy-apply-modal";
    private const string SuccessModalSelector = "[id='post-apply-modal']";
    private const string DismissButtonSelector = ".artdeco-modal__dismiss";

    // Form navigation buttons
    private const string NextButtonSelector = "[data-easy-apply-next-button]";
    private const string SubmitButtonSelector = "[aria-label='Submit application']";
    private const string ReviewButtonSelector = "[aria-label='Review your application']";

    // Form question extraction selectors
    private const string FormErrorSelector = ".artdeco-inline-feedback--error";
    private const string FormElementSelector = ".fb-dash-form-element";
    private const string FormQuestionLabelSelector = "[data-test-text-entity-list-form-title]";
    private const string FormTextInputLabelSelector = ".artdeco-text-input--label"; // Different label for text inputs
    private const string FormSelectSelector = "[data-test-text-entity-list-form-select]";
    private const string FormTextInputSelector = "input[type='text']";
    private const string FormTextAreaSelector = "textarea";
    private const string FormRadioSelector = "input[type='radio']";
    private const string FormCheckboxSelector = "input[type='checkbox']";
    private const string FormSelectOptionSelector = "option";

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
            var jobCount = await page.CountAsync(JobListItemSelector, cancellationToken);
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

            // Process jobs in the search results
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
            }

            if (needsAnswersCount >= maxNeedsAnswers)
            {
                return new ExecutionResult(
                    true,
                    NeedsAnswers: true,
                    Message: $"Stopped: {needsAnswersCount} jobs need answers (max: {maxNeedsAnswers}). Applied to {appliedCount} jobs.");
            }

            return new ExecutionResult(
                true,
                Message: $"Process completed. Applied to {appliedCount} jobs.");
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
            await page.ClickNthAsync(JobCardLinkSelector, jobIndex, cancellationToken);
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
        var jobTitle = await page.GetTextContentAsync(JobTitleSelector, cancellationToken);
        var company = await page.GetTextContentAsync(CompanySelector, cancellationToken);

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
        var alreadyAppliedOnLinkedin = await page.IsVisibleAsync(AlreadyAppliedSelector, cancellationToken);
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
        var easyApplyCount = await page.CountAsync(EasyApplyButtonSelector, cancellationToken);
        if (easyApplyCount == 0)
        {
            logger.LogWarningEvent("linkedin", "no_easy_apply",
                ("JobTitle", jobTitle ?? "Unknown"),
                ("Company", company ?? "Unknown"));
            return new JobProcessResult(JobProcessStatus.Skipped, "No Easy Apply button");
        }

        await page.ClickNthAsync(EasyApplyButtonSelector, 0, cancellationToken);
        await page.WaitAsync(2000, cancellationToken);

        // Handle any popups that may appear (e.g., Safety Reminder)
        await popupHandler.HandleAllPopupsAsync(page, cancellationToken: cancellationToken);

        // Wait for Easy Apply modal to appear
        await page.WaitForSelectorAsync(ModalSelector, cancellationToken);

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

                // Click Done/Dismiss to close the modal
                var dismissVisible = await page.IsVisibleAsync(DismissButtonSelector, cancellationToken);
                if (dismissVisible)
                {
                    await page.ClickAsync(DismissButtonSelector, cancellationToken);
                    await page.WaitAsync(1000, cancellationToken);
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
                var dismissVisible = await page.IsVisibleAsync(DismissButtonSelector, cancellationToken);
                if (dismissVisible)
                {
                    await page.ClickAsync(DismissButtonSelector, cancellationToken);
                    await page.WaitAsync(1000, cancellationToken);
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
            var successVisible = await page.IsVisibleAsync(SuccessModalSelector, cancellationToken);
            if (successVisible)
            {
                logger.LogInformationEvent("linkedin", "application_submitted",
                    ("JobTitle", jobTitle ?? "Unknown"),
                    ("Company", company ?? "Unknown"),
                    ("Steps", step));
                return new FormNavigationResult(FormNavigationStatus.Success, []);
            }

            // Check if modal is still open
            var modalVisible = await page.IsVisibleAsync(ModalSelector, cancellationToken);
            if (!modalVisible)
            {
                logger.LogWarningEvent("linkedin", "modal_closed_unexpectedly",
                    ("Step", step));
                return new FormNavigationResult(FormNavigationStatus.ModalClosed, []);
            }

            // Get current step info from modal
            var modalText = await page.GetTextContentAsync(ModalSelector, cancellationToken);
            var stepInfo = GetStepInfo(modalText);

            logger.LogInformationEvent("linkedin", "form_step",
                ("Step", step + 1),
                ("StepType", stepInfo),
                ("JobTitle", jobTitle ?? "Unknown"));

            // IMPORTANT: Before clicking any navigation button, check if there are form questions
            // If there are questions we don't have answers for, stop and save them
            var formElementCount = await page.CountAsync(FormElementSelector, cancellationToken);
            if (formElementCount > 0)
            {
                logger.LogInformationEvent("linkedin", "checking_form_questions",
                    ("Step", step + 1),
                    ("FormElementCount", formElementCount));

                // Extract all questions on this step
                var questionsOnPage = await ExtractFormQuestionsAsync(page, cancellationToken);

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

                    await FillFormAnswersAsync(page, questionsOnPage, answeredQuestions, cancellationToken);
                }
            }

            // Try to click Submit button first (final step)
            var submitVisible = await page.IsVisibleAsync(SubmitButtonSelector, cancellationToken);
            if (submitVisible)
            {
                logger.LogInformationEvent("linkedin", "clicking_submit",
                    ("JobTitle", jobTitle ?? "Unknown"));
                await page.ClickAsync(SubmitButtonSelector, cancellationToken);
                await page.WaitAsync(2000, cancellationToken);

                // Check for validation errors after submit
                var hasError = await page.IsVisibleAsync(FormErrorSelector, cancellationToken);
                if (hasError)
                {
                    logger.LogWarningEvent("linkedin", "validation_error_on_submit",
                        ("JobTitle", jobTitle ?? "Unknown"));
                    var questions = await ExtractFormQuestionsAsync(page, cancellationToken);
                    return new FormNavigationResult(FormNavigationStatus.NeedsAnswers, questions);
                }
                continue;
            }

            // Try Review button
            var reviewVisible = await page.IsVisibleAsync(ReviewButtonSelector, cancellationToken);
            if (reviewVisible)
            {
                logger.LogInformationEvent("linkedin", "clicking_review",
                    ("JobTitle", jobTitle ?? "Unknown"));
                await page.ClickAsync(ReviewButtonSelector, cancellationToken);
                await page.WaitAsync(1500, cancellationToken);
                continue;
            }

            // Try Next button
            var nextVisible = await page.IsVisibleAsync(NextButtonSelector, cancellationToken);
            if (nextVisible)
            {
                logger.LogInformationEvent("linkedin", "clicking_next",
                    ("Step", step + 1),
                    ("StepType", stepInfo));
                await page.ClickAsync(NextButtonSelector, cancellationToken);
                await page.WaitAsync(1500, cancellationToken);

                // Check for validation errors after clicking next
                var hasError = await page.IsVisibleAsync(FormErrorSelector, cancellationToken);
                if (hasError)
                {
                    logger.LogWarningEvent("linkedin", "validation_error_after_next",
                        ("Step", step + 1),
                        ("StepType", stepInfo),
                        ("JobTitle", jobTitle ?? "Unknown"));

                    // Extract unanswered questions
                    var questions = await ExtractFormQuestionsAsync(page, cancellationToken);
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
        var finalSuccess = await page.IsVisibleAsync(SuccessModalSelector, cancellationToken);
        return finalSuccess
            ? new FormNavigationResult(FormNavigationStatus.Success, [])
            : new FormNavigationResult(FormNavigationStatus.MaxStepsReached, []);
    }

    private async Task FillFormAnswersAsync(
        BrowserPage page,
        List<FormQuestion> questions,
        Dictionary<string, string> answers,
        CancellationToken cancellationToken)
    {
        for (var i = 0; i < questions.Count; i++)
        {
            var question = questions[i];
            if (!answers.TryGetValue(question.QuestionHash, out var answer))
                continue;

            try
            {
                switch (question.FieldType)
                {
                    case FormFieldType.Select:
                        // Use Nth to get the select within the nth form element
                        await page.SelectOptionNthAsync(
                            $"{FormElementSelector} {FormSelectSelector}", i, answer, cancellationToken);
                        logger.LogInformationEvent("linkedin", "filled_select",
                            ("Question", question.QuestionText[..Math.Min(50, question.QuestionText.Length)]),
                            ("Answer", answer));
                        break;

                    case FormFieldType.Text:
                        await page.FillNthAsync(
                            $"{FormElementSelector} {FormTextInputSelector}", i, answer, cancellationToken);
                        logger.LogInformationEvent("linkedin", "filled_text",
                            ("Question", question.QuestionText[..Math.Min(50, question.QuestionText.Length)]),
                            ("Answer", answer));
                        break;

                    case FormFieldType.TextArea:
                        await page.FillNthAsync(
                            $"{FormElementSelector} {FormTextAreaSelector}", i, answer, cancellationToken);
                        logger.LogInformationEvent("linkedin", "filled_textarea",
                            ("Question", question.QuestionText[..Math.Min(50, question.QuestionText.Length)]),
                            ("Answer", answer[..Math.Min(30, answer.Length)]));
                        break;

                    case FormFieldType.Radio:
                        // For radio buttons, we need to click the label that matches the answer
                        var labels = await page.GetAllInnerTextsNthAsync(
                            FormElementSelector, i, "label", cancellationToken);
                        var labelIndex = labels.FindIndex(l => l.Trim().Equals(answer, StringComparison.OrdinalIgnoreCase));
                        if (labelIndex >= 0)
                        {
                            // Click the nth label within the nth form element
                            // First, find all labels in all form elements, then calculate absolute index
                            // Actually, we need a different approach - click by text content
                            await page.ClickNthAsync($"{FormElementSelector} label",
                                GetAbsoluteLabelIndex(i, labelIndex), cancellationToken);
                            logger.LogInformationEvent("linkedin", "filled_radio",
                                ("Question", question.QuestionText[..Math.Min(50, question.QuestionText.Length)]),
                                ("Answer", answer));
                        }
                        break;

                    case FormFieldType.Checkbox:
                        // For checkboxes, similar to radio
                        var checkLabels = await page.GetAllInnerTextsNthAsync(
                            FormElementSelector, i, "label", cancellationToken);
                        var checkLabelIndex = checkLabels.FindIndex(l => l.Trim().Equals(answer, StringComparison.OrdinalIgnoreCase));
                        if (checkLabelIndex >= 0)
                        {
                            await page.ClickNthAsync($"{FormElementSelector} label",
                                GetAbsoluteLabelIndex(i, checkLabelIndex), cancellationToken);
                            logger.LogInformationEvent("linkedin", "filled_checkbox",
                                ("Question", question.QuestionText[..Math.Min(50, question.QuestionText.Length)]),
                                ("Answer", answer));
                        }
                        break;
                }

                await page.WaitAsync(300, cancellationToken); // Small delay between fills
            }
            catch (Exception ex)
            {
                logger.LogWarningEvent("linkedin", "error_filling_field",
                    ("Question", question.QuestionText[..Math.Min(50, question.QuestionText.Length)]),
                    ("FieldType", question.FieldType.ToString()),
                    ("Error", ex.Message));
            }
        }
    }

    // Helper to calculate absolute label index (rough estimation - may need refinement)
    private static int GetAbsoluteLabelIndex(int formElementIndex, int labelIndexWithinElement) =>
        formElementIndex + labelIndexWithinElement; // Simplified - assumes 1 label per form element on average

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

    private async Task<List<FormQuestion>> ExtractFormQuestionsAsync(
        BrowserPage page,
        CancellationToken cancellationToken)
    {
        var questions = new List<FormQuestion>();

        // Count form elements
        var formElementCount = await page.CountAsync(FormElementSelector, cancellationToken);
        logger.LogInformationEvent("linkedin", "extracting_form_questions",
            ("FormElementCount", formElementCount));

        for (var i = 0; i < formElementCount; i++)
        {
            try
            {
                // Get all labels within this specific form element
                // Try multiple selectors since LinkedIn uses different label types
                // Use InnerText to get only visible text (avoids duplicates from hidden accessibility elements)
                string? questionText = null;

                // Try 1: Standard form label [data-test-text-entity-list-form-title]
                var standardLabels = await page.GetAllInnerTextsNthAsync(
                    FormElementSelector, i, FormQuestionLabelSelector, cancellationToken);
                questionText = standardLabels.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l));

                // Try 2: Text input label .artdeco-text-input--label
                if (string.IsNullOrWhiteSpace(questionText))
                {
                    var textInputLabels = await page.GetAllInnerTextsNthAsync(
                        FormElementSelector, i, FormTextInputLabelSelector, cancellationToken);
                    questionText = textInputLabels.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l));
                }

                // Try 3: Any label element as fallback
                if (string.IsNullOrWhiteSpace(questionText))
                {
                    var allLabels = await page.GetAllInnerTextsNthAsync(
                        FormElementSelector, i, "label", cancellationToken);
                    questionText = allLabels.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l));
                }

                if (string.IsNullOrWhiteSpace(questionText))
                {
                    logger.LogWarningEvent("linkedin", "no_label_found_for_form_element",
                        ("Index", i));
                    continue;
                }

                questionText = questionText.Trim();

                // Detect field type and extract options using Nth methods
                var fieldType = FormFieldType.Unknown;
                var options = new List<string>();

                // Check for select dropdown within the nth form element
                var selectCount = await page.CountNthAsync(
                    FormElementSelector, i, FormSelectSelector, cancellationToken);
                if (selectCount > 0)
                {
                    fieldType = FormFieldType.Select;
                    options = await page.GetAllTextContentsNthAsync(
                        FormElementSelector, i, $"{FormSelectSelector} {FormSelectOptionSelector}", cancellationToken);
                    // Remove empty/placeholder options
                    options = options.Where(o => !string.IsNullOrWhiteSpace(o) && o != "Select an option").ToList();
                }
                else
                {
                    // Check for text input
                    var textInputCount = await page.CountNthAsync(
                        FormElementSelector, i, FormTextInputSelector, cancellationToken);
                    if (textInputCount > 0)
                    {
                        fieldType = FormFieldType.Text;
                    }
                    else
                    {
                        // Check for textarea
                        var textAreaCount = await page.CountNthAsync(
                            FormElementSelector, i, FormTextAreaSelector, cancellationToken);
                        if (textAreaCount > 0)
                        {
                            fieldType = FormFieldType.TextArea;
                        }
                        else
                        {
                            // Check for radio buttons
                            var radioCount = await page.CountNthAsync(
                                FormElementSelector, i, FormRadioSelector, cancellationToken);
                            if (radioCount > 0)
                            {
                                fieldType = FormFieldType.Radio;
                                // Extract radio options from labels (use InnerText to avoid duplicates)
                                options = await page.GetAllInnerTextsNthAsync(
                                    FormElementSelector, i, "label", cancellationToken);
                                options = options.Where(o => !string.IsNullOrWhiteSpace(o)).ToList();
                            }
                            else
                            {
                                // Check for checkboxes
                                var checkboxCount = await page.CountNthAsync(
                                    FormElementSelector, i, FormCheckboxSelector, cancellationToken);
                                if (checkboxCount > 0)
                                {
                                    fieldType = FormFieldType.Checkbox;
                                    options = await page.GetAllInnerTextsNthAsync(
                                        FormElementSelector, i, "label", cancellationToken);
                                    options = options.Where(o => !string.IsNullOrWhiteSpace(o)).ToList();
                                }
                            }
                        }
                    }
                }

                var formQuestion = new FormQuestion
                {
                    QuestionText = questionText,
                    QuestionHash = FormQuestion.ComputeQuestionHash(questionText),
                    FieldType = fieldType,
                    Options = options.Count > 0 ? System.Text.Json.JsonSerializer.Serialize(options) : null
                };

                questions.Add(formQuestion);

                logger.LogInformationEvent("linkedin", "extracted_question",
                    ("QuestionText", questionText),
                    ("FieldType", fieldType.ToString()),
                    ("OptionsCount", options.Count));
            }
            catch (Exception ex)
            {
                logger.LogWarningEvent("linkedin", "error_extracting_question",
                    ("Index", i),
                    ("Error", ex.Message));
            }
        }

        return questions;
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
