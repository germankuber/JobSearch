using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.Browser;
using JobSearch.Api.Services.Storage;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Services.Executors.ExternalJobSites;

public class AshbyJobApplicationHandler(
    ApplicationDbContext dbContext,
    AshbyFormExtractor formExtractor,
    AshbyFormStateDetector stateDetector,
    IBlobStorageService blobStorageService,
    IStructuredLogger<AshbyJobApplicationHandler> logger) : IExternalJobApplicationHandler
{
    private const string ResumeContainerName = "resumes";
    private static readonly string[] PossibleResumeExtensions = [".pdf", ".doc", ".docx", ".odt", ".rtf"];

    public string Domain => "jobs.ashbyhq.com";

    public async Task<ExternalApplicationResult> ApplyAsync(BrowserPage page, ExternalApplicationContext context, CancellationToken cancellationToken)
    {
        try
        {
            logger.LogInformationEvent("ashby", "starting_application",
                ("SourceUrl", context.SourceUrl),
                ("ExternalUrl", context.JobUrl));

            // Use SourceUrl (RemoteYeah URL) for tracking - check is already done in RemoteYeahConfigurationExecutor
            // but we keep this as a safety check
            var urlHash = AppliedJob.ComputeUrlHash(context.SourceUrl);
            var existingJob = await dbContext.AppliedJobs
                .FirstOrDefaultAsync(aj => aj.UrlHash == urlHash, cancellationToken);

            if (existingJob?.Status == AppliedJobStatus.Applied ||
                existingJob?.Status == AppliedJobStatus.AlreadyApplied)
            {
                logger.LogInformationEvent("ashby", "job_already_applied_in_db",
                    ("SourceUrl", context.SourceUrl),
                    ("Status", existingJob.Status.ToString()),
                    ("AppliedAt", existingJob.AppliedAt.ToString("yyyy-MM-dd HH:mm")));

                return new ExternalApplicationResult(
                    true,
                    AlreadyApplied: true,
                    AppliedJob: existingJob,
                    Message: $"Already applied to this job on {existingJob.AppliedAt:yyyy-MM-dd}");
            }

            // Wait for page to load
            await page.WaitAsync(2000, cancellationToken);

            var currentUrl = await page.GetUrlAsync(cancellationToken);
            logger.LogInformationEvent("ashby", "page_loaded",
                ("Url", currentUrl));

            // Look for "Apply for this Job" button
            var applyButtonCount = await page.CountAsync(AshbyStateSelectors.ApplyButton, cancellationToken);
            logger.LogInformationEvent("ashby", "apply_button_check",
                ("Count", applyButtonCount));

            if (applyButtonCount > 0)
            {
                logger.LogInformationEvent("ashby", "clicking_apply_button");

                await page.ClickAsync(AshbyStateSelectors.ApplyButton, cancellationToken);
                await page.WaitAsync(2000, cancellationToken);

                var newUrl = await page.GetUrlAsync(cancellationToken);
                logger.LogInformationEvent("ashby", "apply_button_clicked",
                    ("NewUrl", newUrl));
            }

            // Now we should be on the application form page
            // Check if form exists
            var formCount = await page.CountAsync(AshbyStateSelectors.FormContainer, cancellationToken);
            logger.LogInformationEvent("ashby", "form_container_check",
                ("FormContainerCount", formCount));

            if (formCount == 0)
            {
                // Try to get page HTML to debug
                var pageTitle = await page.GetTitleAsync(cancellationToken);
                logger.LogWarningEvent("ashby", "form_not_found",
                    ("Url", currentUrl),
                    ("PageTitle", pageTitle));
                return new ExternalApplicationResult(false, Error: "Application form not found");
            }

            // Try to use autofill from resume if available
            await TryAutofillFromResumeAsync(page, cancellationToken);

            // Check field entries count before extraction
            var fieldEntryCount = await page.CountAsync(AshbyStateSelectors.FieldEntry, cancellationToken);
            logger.LogInformationEvent("ashby", "field_entries_check",
                ("FieldEntryCount", fieldEntryCount));

            // Extract form questions
            var extractedQuestions = await formExtractor.ExtractFormQuestionsAsync(page, cancellationToken);
            logger.LogInformationEvent("ashby", "questions_extracted",
                ("Count", extractedQuestions.Count));

            if (extractedQuestions.Count == 0)
            {
                return new ExternalApplicationResult(
                    true,
                    Message: "No questions found in form (may only have file uploads)");
            }

            // Check which questions we have answers for
            var questionHashes = extractedQuestions.Select(q => q.Question.QuestionHash).ToList();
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

            var unansweredQuestions = extractedQuestions
                .Where(eq => !handledHashes.Contains(eq.Question.QuestionHash))
                .ToList();

            logger.LogInformationEvent("ashby", "answer_check",
                ("TotalQuestions", extractedQuestions.Count),
                ("AnsweredCount", answeredQuestions.Count),
                ("UnansweredCount", unansweredQuestions.Count));

            if (unansweredQuestions.Count > 0)
            {
                // Create or get the AppliedJob (urlHash already computed at start)
                var appliedJob = await dbContext.AppliedJobs
                    .FirstOrDefaultAsync(aj => aj.UrlHash == urlHash, cancellationToken);

                if (appliedJob == null)
                {
                    appliedJob = new AppliedJob
                    {
                        Url = context.SourceUrl,
                        UrlHash = urlHash,
                        JobTitle = context.JobTitle,
                        Company = context.Company,
                        Status = AppliedJobStatus.NeedsAnswers,
                        ProcessId = context.ProcessId
                    };
                    dbContext.AppliedJobs.Add(appliedJob);
                    await dbContext.SaveChangesAsync(cancellationToken);

                    logger.LogInformationEvent("ashby", "applied_job_created",
                        ("JobTitle", context.JobTitle ?? "Unknown"),
                        ("Company", context.Company ?? "Unknown"),
                        ("AppliedJobId", appliedJob.Id));
                }
                else
                {
                    appliedJob.Status = AppliedJobStatus.NeedsAnswers;
                    await dbContext.SaveChangesAsync(cancellationToken);
                }

                // Save unanswered questions and link to AppliedJob
                var newQuestionsCount = 0;
                foreach (var extracted in unansweredQuestions)
                {
                    var question = extracted.Question;
                    var existingQuestion = await dbContext.FormQuestions
                        .FirstOrDefaultAsync(q => q.QuestionHash == question.QuestionHash, cancellationToken);

                    if (existingQuestion == null)
                    {
                        question.ConfigurationId = context.ConfigurationId;
                        dbContext.FormQuestions.Add(question);
                        await dbContext.SaveChangesAsync(cancellationToken);
                        existingQuestion = question;
                        newQuestionsCount++;

                        logger.LogInformationEvent("ashby", "question_saved",
                            ("QuestionText", question.QuestionText),
                            ("FieldType", question.FieldType.ToString()),
                            ("ConfigurationId", context.ConfigurationId));
                    }

                    // Link question to AppliedJob if not already linked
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

                logger.LogInformationEvent("ashby", "questions_save_summary",
                    ("NewQuestionsSaved", newQuestionsCount),
                    ("AlreadyExisted", unansweredQuestions.Count - newQuestionsCount),
                    ("AppliedJobId", appliedJob.Id));

                return new ExternalApplicationResult(
                    true,
                    NeedsAnswers: true,
                    Message: $"Form has {unansweredQuestions.Count} questions that need answers");
            }

            // All questions have answers - fill the form
            logger.LogInformationEvent("ashby", "all_questions_answered",
                ("Count", extractedQuestions.Count));

            // Fill each field that is empty (not auto-filled)
            var filledCount = 0;
            var skippedCount = 0;

            foreach (var extracted in extractedQuestions)
            {
                var question = extracted.Question;
                var fieldIndex = extracted.FieldIndex;

                if (!answeredQuestions.TryGetValue(question.QuestionHash, out var answer))
                {
                    logger.LogWarningEvent("ashby", "answer_not_found",
                        ("QuestionText", question.QuestionText));
                    continue;
                }

                try
                {
                    // Check if field already has a value (from autofill)
                    var currentValue = await GetFieldValueAsync(page, fieldIndex, question.FieldType, cancellationToken);

                    if (!string.IsNullOrWhiteSpace(currentValue))
                    {
                        logger.LogInformationEvent("ashby", "field_already_filled",
                            ("QuestionText", question.QuestionText),
                            ("CurrentValue", currentValue.Length > 50 ? currentValue[..50] + "..." : currentValue),
                            ("FieldIndex", fieldIndex));
                        skippedCount++;
                        continue;
                    }

                    // Fill the empty field
                    await FillFieldAsync(page, fieldIndex, question.FieldType, answer, cancellationToken);

                    logger.LogInformationEvent("ashby", "field_filled",
                        ("QuestionText", question.QuestionText),
                        ("Answer", answer.Length > 50 ? answer[..50] + "..." : answer),
                        ("FieldType", question.FieldType.ToString()),
                        ("FieldIndex", fieldIndex));
                    filledCount++;

                    // Small delay between fills to avoid issues
                    await page.WaitAsync(200, cancellationToken);
                }
                catch (Exception ex)
                {
                    logger.LogWarningEvent("ashby", "field_fill_error",
                        ("QuestionText", question.QuestionText),
                        ("FieldIndex", fieldIndex),
                        ("Error", ex.Message));
                }
            }

            logger.LogInformationEvent("ashby", "form_fill_completed",
                ("FilledCount", filledCount),
                ("SkippedAutoFilled", skippedCount),
                ("TotalQuestions", extractedQuestions.Count));

            // Click submit button
            var submitButtonCount = await page.CountAsync(AshbyStateSelectors.SubmitButton, cancellationToken);
            if (submitButtonCount == 0)
            {
                logger.LogWarningEvent("ashby", "submit_button_not_found");
                return new ExternalApplicationResult(
                    true,
                    Message: $"Form filled but submit button not found. {filledCount} fields filled, {skippedCount} auto-filled.");
            }

            logger.LogInformationEvent("ashby", "clicking_submit_button");
            await page.ClickAsync(AshbyStateSelectors.SubmitButton, cancellationToken);

            // Wait for success state using the state detector
            var successDetected = await stateDetector.WaitForSuccessAsync(page, 10000, cancellationToken);

            if (!successDetected)
            {
                // Check for validation errors
                var stateResult = await stateDetector.DetectStateAsync(page, cancellationToken);

                if (stateResult.State == AshbyFormState.ValidationError)
                {
                    logger.LogWarningEvent("ashby", "validation_errors_after_submit",
                        ("Errors", string.Join("; ", stateResult.ValidationErrors ?? [])));
                    return new ExternalApplicationResult(
                        false,
                        Error: $"Form has validation errors: {string.Join(", ", stateResult.ValidationErrors ?? [])}");
                }

                // Form still visible without errors, might be slow or need manual verification
                logger.LogWarningEvent("ashby", "submit_may_have_failed",
                    ("State", stateResult.State.ToString()),
                    ("Message", stateResult.Message ?? ""));
                return new ExternalApplicationResult(
                    true,
                    Message: "Form submitted but confirmation not detected. Please verify manually.");
            }

            logger.LogInformationEvent("ashby", "application_submitted_successfully");

            // Save the AppliedJob with status Applied (urlHash already computed at start)
            var savedJob = await dbContext.AppliedJobs
                .FirstOrDefaultAsync(aj => aj.UrlHash == urlHash, cancellationToken);

            if (savedJob != null)
            {
                savedJob.Status = AppliedJobStatus.Applied;
                savedJob.AppliedAt = DateTime.UtcNow;
            }
            else
            {
                savedJob = new AppliedJob
                {
                    Url = context.SourceUrl,
                    UrlHash = urlHash,
                    JobTitle = context.JobTitle,
                    Company = context.Company,
                    Status = AppliedJobStatus.Applied,
                    AppliedAt = DateTime.UtcNow,
                    ProcessId = context.ProcessId
                };
                dbContext.AppliedJobs.Add(savedJob);
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            logger.LogInformationEvent("ashby", "applied_job_saved",
                ("JobTitle", context.JobTitle ?? "Unknown"),
                ("Company", context.Company ?? "Unknown"),
                ("AppliedJobId", savedJob.Id),
                ("Status", AppliedJobStatus.Applied.ToString()));

            return new ExternalApplicationResult(
                true,
                Applied: true,
                AppliedJob: savedJob,
                Message: $"Application submitted successfully. {filledCount} fields filled, {skippedCount} auto-filled.");
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, "ashby", "application_error");
            return new ExternalApplicationResult(false, Error: ex.Message);
        }
    }

    private async Task TryAutofillFromResumeAsync(BrowserPage page, CancellationToken cancellationToken)
    {
        try
        {
            // Check if autofill section exists
            var autofillCount = await page.CountAsync(AshbyStateSelectors.AutofillRoot, cancellationToken);
            if (autofillCount == 0)
            {
                logger.LogInformationEvent("ashby", "autofill_not_available",
                    ("Reason", "Autofill section not found on page"));
                return;
            }

            logger.LogInformationEvent("ashby", "autofill_section_found");

            // Find the resume in blob storage
            string? resumeBlobName = null;
            byte[]? resumeContent = null;

            foreach (var ext in PossibleResumeExtensions)
            {
                var blobName = $"current-resume{ext}";
                if (await blobStorageService.ExistsAsync(ResumeContainerName, blobName, cancellationToken))
                {
                    var stream = await blobStorageService.DownloadAsync(ResumeContainerName, blobName, cancellationToken);
                    if (stream != null)
                    {
                        using var memoryStream = new MemoryStream();
                        await stream.CopyToAsync(memoryStream, cancellationToken);
                        resumeContent = memoryStream.ToArray();
                        resumeBlobName = blobName;
                        break;
                    }
                }
            }

            if (resumeContent == null || resumeBlobName == null)
            {
                logger.LogInformationEvent("ashby", "autofill_skipped",
                    ("Reason", "No resume found in storage"));
                return;
            }

            logger.LogInformationEvent("ashby", "resume_found",
                ("BlobName", resumeBlobName),
                ("Size", resumeContent.Length));

            // Upload the resume to the autofill input
            await page.SetInputFilesAsync(AshbyStateSelectors.AutofillFileInput, resumeContent, resumeBlobName, cancellationToken);

            logger.LogInformationEvent("ashby", "resume_uploaded_to_autofill");

            // Wait for autofill to process (the pending state appears while parsing)
            // Give it up to 15 seconds to complete
            for (var i = 0; i < 15; i++)
            {
                await page.WaitAsync(1000, cancellationToken);

                // Check if pending state is still visible
                var pendingCount = await page.CountAsync(AshbyStateSelectors.AutofillPendingState, cancellationToken);
                if (pendingCount == 0)
                {
                    logger.LogInformationEvent("ashby", "autofill_completed",
                        ("WaitTime", $"{i + 1}s"));
                    return;
                }
            }

            logger.LogWarningEvent("ashby", "autofill_timeout",
                ("Reason", "Autofill took too long to complete"));
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent("ashby", "autofill_error",
                ("Error", ex.Message));
            // Don't fail the application if autofill fails, just log and continue
        }
    }

    private async Task<string?> GetFieldValueAsync(BrowserPage page, int fieldIndex, FormFieldType fieldType, CancellationToken cancellationToken)
    {
        var fieldSelector = $"{AshbyStateSelectors.FieldEntry}:nth-child({fieldIndex + 1})";

        return fieldType switch
        {
            FormFieldType.TextArea => await page.EvaluateAsync<string?>(
                $"document.querySelector(\"{fieldSelector} textarea\")?.value || ''", cancellationToken),
            FormFieldType.Select => await page.EvaluateAsync<string?>(
                $"document.querySelector(\"{fieldSelector} select\")?.value || ''", cancellationToken),
            _ => await page.EvaluateAsync<string?>(
                $"document.querySelector(\"{fieldSelector} input[type='text'], {fieldSelector} input[type='email'], {fieldSelector} input[type='tel'], {fieldSelector} input[type='url']\")?.value || ''", cancellationToken)
        };
    }

    private async Task FillFieldAsync(BrowserPage page, int fieldIndex, FormFieldType fieldType, string value, CancellationToken cancellationToken)
    {
        var fieldSelector = $"{AshbyStateSelectors.FieldEntry}:nth-child({fieldIndex + 1})";

        switch (fieldType)
        {
            case FormFieldType.TextArea:
                await page.FillAsync($"{fieldSelector} textarea", value, cancellationToken);
                break;
            case FormFieldType.Select:
                await page.SelectOptionAsync($"{fieldSelector} select", value, cancellationToken);
                break;
            default:
                // Text, Email, Tel, URL inputs
                var inputSelector = $"{fieldSelector} input[type='text'], {fieldSelector} input[type='email'], {fieldSelector} input[type='tel'], {fieldSelector} input[type='url']";
                await page.FillAsync(inputSelector, value, cancellationToken);
                break;
        }
    }
}
