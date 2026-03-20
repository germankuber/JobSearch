using JobSearch.Infrastructure.Logging;
using JobSearch.Infrastructure.Browser;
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
        logger.LogInformationEvent("ashby", ">>> APPLY_ASYNC_START <<<",
            ("SourceUrl", context.SourceUrl),
            ("ExternalUrl", context.JobUrl),
            ("ConfigurationId", context.ConfigurationId),
            ("ProcessId", context.ProcessId),
            ("JobTitle", context.JobTitle ?? "null"),
            ("Company", context.Company ?? "null"));

        try
        {
            logger.LogInformationEvent("ashby", "step_1_check_existing_job");

            // Use SourceUrl (RemoteYeah URL) for tracking - check is already done in RemoteYeahConfigurationExecutor
            // but we keep this as a safety check
            var urlHash = AppliedJob.ComputeUrlHash(context.SourceUrl);
            logger.LogInformationEvent("ashby", "url_hash_computed",
                ("UrlHash", urlHash));

            var existingJob = await dbContext.AppliedJobs
                .FirstOrDefaultAsync(aj => aj.UrlHash == urlHash, cancellationToken);

            logger.LogInformationEvent("ashby", "existing_job_check",
                ("Found", existingJob != null),
                ("Status", existingJob?.Status.ToString() ?? "N/A"));

            if (existingJob?.Status == AppliedJobStatus.Applied ||
                existingJob?.Status == AppliedJobStatus.AlreadyApplied)
            {
                logger.LogInformationEvent("ashby", "EARLY_RETURN_already_applied",
                    ("SourceUrl", context.SourceUrl),
                    ("Status", existingJob.Status.ToString()),
                    ("AppliedAt", existingJob.AppliedAt.ToString("yyyy-MM-dd HH:mm")));

                return new ExternalApplicationResult(
                    true,
                    AlreadyApplied: true,
                    AppliedJob: existingJob,
                    Message: $"Already applied to this job on {existingJob.AppliedAt:yyyy-MM-dd}");
            }

            logger.LogInformationEvent("ashby", "step_2_wait_for_page_load");
            // Wait for page to load
            await page.WaitAsync(2000, cancellationToken);

            var currentUrl = await page.GetUrlAsync(cancellationToken);
            logger.LogInformationEvent("ashby", "page_loaded",
                ("Url", currentUrl));

            // Extract job description before clicking Apply (it may be hidden after)
            logger.LogInformationEvent("ashby", "step_2b_extract_job_description");
            var jobDescription = await ExtractJobDescriptionAsync(page, cancellationToken);

            logger.LogInformationEvent("ashby", "step_3_check_apply_button",
                ("Selector", AshbyStateSelectors.ApplyButton));

            // Look for "Apply for this Job" button
            var applyButtonCount = await page.CountAsync(AshbyStateSelectors.ApplyButton, cancellationToken);
            logger.LogInformationEvent("ashby", "apply_button_count",
                ("Count", applyButtonCount));

            if (applyButtonCount > 0)
            {
                logger.LogInformationEvent("ashby", "step_3a_clicking_apply_button");

                await page.ClickAsync(AshbyStateSelectors.ApplyButton, cancellationToken);
                await page.WaitAsync(2000, cancellationToken);

                var newUrl = await page.GetUrlAsync(cancellationToken);
                logger.LogInformationEvent("ashby", "apply_button_clicked",
                    ("NewUrl", newUrl));
            }

            logger.LogInformationEvent("ashby", "step_4_check_form_container",
                ("Selector", AshbyStateSelectors.FormContainer));

            // Now we should be on the application form page
            // Check if form exists
            var formCount = await page.CountAsync(AshbyStateSelectors.FormContainer, cancellationToken);
            logger.LogInformationEvent("ashby", "form_container_count",
                ("FormContainerCount", formCount));

            if (formCount == 0)
            {
                // Try to get page HTML to debug
                var pageTitle = await page.GetTitleAsync(cancellationToken);
                logger.LogWarningEvent("ashby", "EARLY_RETURN_form_not_found",
                    ("Url", currentUrl),
                    ("PageTitle", pageTitle));
                return new ExternalApplicationResult(false, Error: "Application form not found");
            }

            logger.LogInformationEvent("ashby", "step_5_try_autofill");
            // Try to use autofill from resume if available
            await TryAutofillFromResumeAsync(page, cancellationToken);
            logger.LogInformationEvent("ashby", "step_5_autofill_completed");

            logger.LogInformationEvent("ashby", "step_6_count_field_entries",
                ("Selector", AshbyStateSelectors.FieldEntry));

            // Check field entries count before extraction
            var fieldEntryCount = await page.CountAsync(AshbyStateSelectors.FieldEntry, cancellationToken);
            logger.LogInformationEvent("ashby", "field_entries_found",
                ("FieldEntryCount", fieldEntryCount));

            logger.LogInformationEvent("ashby", "step_7_extract_questions");
            // Extract form questions
            var extractedQuestions = await formExtractor.ExtractFormQuestionsAsync(page, cancellationToken);
            logger.LogInformationEvent("ashby", "questions_extracted",
                ("Count", extractedQuestions.Count));

            // Log each extracted question for debugging
            for (var i = 0; i < extractedQuestions.Count; i++)
            {
                var eq = extractedQuestions[i];
                logger.LogInformationEvent("ashby", "extracted_question_detail",
                    ("Index", i),
                    ("FieldIndex", eq.FieldIndex),
                    ("QuestionText", eq.Question.QuestionText),
                    ("FieldType", eq.Question.FieldType.ToString()),
                    ("IsRequired", eq.Question.IsRequired),
                    ("HasOptions", eq.Question.Options != null));
            }

            if (extractedQuestions.Count == 0)
            {
                logger.LogWarningEvent("ashby", "EARLY_RETURN_no_questions_found",
                    ("FieldEntryCount", fieldEntryCount),
                    ("Message", "No questions extracted - may only have file uploads"));
                return new ExternalApplicationResult(
                    true,
                    Message: "No questions found in form (may only have file uploads)");
            }

            logger.LogInformationEvent("ashby", "step_8_check_db_for_answers");

            // Check which questions we have answers for
            var questionHashes = extractedQuestions.Select(q => q.Question.QuestionHash).ToList();
            logger.LogInformationEvent("ashby", "question_hashes_to_lookup",
                ("Count", questionHashes.Count),
                ("Hashes", string.Join(", ", questionHashes.Take(5))));

            var dbQuestions = await dbContext.FormQuestions
                .Where(q => questionHashes.Contains(q.QuestionHash))
                .ToListAsync(cancellationToken);

            logger.LogInformationEvent("ashby", "db_questions_found",
                ("Count", dbQuestions.Count));

            foreach (var dbq in dbQuestions)
            {
                logger.LogInformationEvent("ashby", "db_question_detail",
                    ("QuestionText", dbq.QuestionText),
                    ("Status", dbq.Status.ToString()),
                    ("HasAnswer", dbq.Answer != null),
                    ("Hash", dbq.QuestionHash));
            }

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

            logger.LogInformationEvent("ashby", "answer_analysis",
                ("TotalExtracted", extractedQuestions.Count),
                ("FoundInDb", dbQuestions.Count),
                ("AnsweredInDb", answeredQuestions.Count),
                ("HandledHashes", handledHashes.Count),
                ("UnansweredCount", unansweredQuestions.Count));

            if (unansweredQuestions.Count > 0)
            {
                logger.LogInformationEvent("ashby", "step_9_has_unanswered_questions",
                    ("Count", unansweredQuestions.Count));

                // Log each unanswered question
                foreach (var uq in unansweredQuestions)
                {
                    logger.LogInformationEvent("ashby", "unanswered_question",
                        ("QuestionText", uq.Question.QuestionText),
                        ("FieldType", uq.Question.FieldType.ToString()),
                        ("Hash", uq.Question.QuestionHash));
                }

                // Create or get the AppliedJob (urlHash already computed at start)
                logger.LogInformationEvent("ashby", "step_9a_lookup_applied_job",
                    ("UrlHash", urlHash));

                var appliedJob = await dbContext.AppliedJobs
                    .FirstOrDefaultAsync(aj => aj.UrlHash == urlHash, cancellationToken);

                logger.LogInformationEvent("ashby", "applied_job_lookup_result",
                    ("Found", appliedJob != null),
                    ("Id", appliedJob?.Id.ToString() ?? "N/A"));

                if (appliedJob == null)
                {
                    logger.LogInformationEvent("ashby", "step_9b_creating_applied_job");

                    appliedJob = new AppliedJob
                    {
                        Url = context.SourceUrl,
                        UrlHash = urlHash,
                        JobTitle = context.JobTitle,
                        Company = context.Company,
                        Status = AppliedJobStatus.NeedsAnswers,
                        ProcessId = context.ProcessId,
                        JobDescription = jobDescription
                    };
                    dbContext.AppliedJobs.Add(appliedJob);
                    await dbContext.SaveChangesAsync(cancellationToken);

                    logger.LogInformationEvent("ashby", "applied_job_created",
                        ("Id", appliedJob.Id),
                        ("JobTitle", context.JobTitle ?? "Unknown"),
                        ("Company", context.Company ?? "Unknown"),
                        ("Status", "NeedsAnswers"),
                        ("HasJobDescription", jobDescription != null));
                }
                else
                {
                    logger.LogInformationEvent("ashby", "step_9b_updating_existing_applied_job",
                        ("Id", appliedJob.Id),
                        ("OldStatus", appliedJob.Status.ToString()));

                    appliedJob.Status = AppliedJobStatus.NeedsAnswers;
                    // Update job description if we have it and it was missing
                    if (jobDescription != null && string.IsNullOrEmpty(appliedJob.JobDescription))
                    {
                        appliedJob.JobDescription = jobDescription;
                    }
                    await dbContext.SaveChangesAsync(cancellationToken);

                    logger.LogInformationEvent("ashby", "applied_job_updated",
                        ("Id", appliedJob.Id),
                        ("NewStatus", "NeedsAnswers"));
                }

                // Save unanswered questions and link to AppliedJob
                logger.LogInformationEvent("ashby", "step_9c_saving_questions",
                    ("Count", unansweredQuestions.Count));

                var newQuestionsCount = 0;
                var linkedCount = 0;

                foreach (var extracted in unansweredQuestions)
                {
                    var question = extracted.Question;
                    logger.LogInformationEvent("ashby", "processing_unanswered_question",
                        ("QuestionText", question.QuestionText),
                        ("Hash", question.QuestionHash));

                    var existingQuestion = await dbContext.FormQuestions
                        .FirstOrDefaultAsync(q => q.QuestionHash == question.QuestionHash, cancellationToken);

                    if (existingQuestion == null)
                    {
                        question.ConfigurationId = context.ConfigurationId;
                        dbContext.FormQuestions.Add(question);
                        await dbContext.SaveChangesAsync(cancellationToken);
                        existingQuestion = question;
                        newQuestionsCount++;

                        logger.LogInformationEvent("ashby", "question_saved_to_db",
                            ("Id", question.Id),
                            ("QuestionText", question.QuestionText),
                            ("FieldType", question.FieldType.ToString()));
                    }
                    else
                    {
                        logger.LogInformationEvent("ashby", "question_already_exists",
                            ("Id", existingQuestion.Id),
                            ("QuestionText", existingQuestion.QuestionText));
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
                        linkedCount++;

                        logger.LogInformationEvent("ashby", "question_linked_to_job",
                            ("AppliedJobId", appliedJob.Id),
                            ("QuestionId", existingQuestion.Id));
                    }
                }

                await dbContext.SaveChangesAsync(cancellationToken);

                logger.LogInformationEvent("ashby", "RETURN_needs_answers",
                    ("AppliedJobId", appliedJob.Id),
                    ("NewQuestionsSaved", newQuestionsCount),
                    ("QuestionsLinked", linkedCount),
                    ("TotalUnanswered", unansweredQuestions.Count));

                return new ExternalApplicationResult(
                    true,
                    NeedsAnswers: true,
                    AppliedJob: appliedJob,
                    Message: $"Form has {unansweredQuestions.Count} questions that need answers");
            }

            // All questions have answers - fill the form
            logger.LogInformationEvent("ashby", "step_10_all_questions_have_answers",
                ("ExtractedCount", extractedQuestions.Count),
                ("AnsweredCount", answeredQuestions.Count));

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
                // Update job description if we have it and it was missing
                if (jobDescription != null && string.IsNullOrEmpty(savedJob.JobDescription))
                {
                    savedJob.JobDescription = jobDescription;
                }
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
                    ProcessId = context.ProcessId,
                    JobDescription = jobDescription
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
            logger.LogErrorEvent(ex, "ashby", ">>> EXCEPTION_IN_APPLY_ASYNC <<<",
                ("ExceptionType", ex.GetType().Name),
                ("Message", ex.Message),
                ("StackTrace", ex.StackTrace ?? "N/A"),
                ("InnerException", ex.InnerException?.Message ?? "N/A"));
            return new ExternalApplicationResult(false, Error: ex.Message);
        }
    }

    private async Task<string?> ExtractJobDescriptionAsync(BrowserPage page, CancellationToken cancellationToken)
    {
        try
        {
            // Ashby job description is in various selectors depending on the page structure
            // Try the overview/description panel first
            var description = await page.GetInnerTextAsync("[id='overview']", cancellationToken);
            if (!string.IsNullOrWhiteSpace(description))
            {
                logger.LogInformationEvent("ashby", "job_description_extracted",
                    ("Selector", "[id='overview']"),
                    ("Length", description.Length));
                return description;
            }

            // Try class-based selectors (Ashby uses generated class names)
            description = await page.GetInnerTextAsync("[class*='_description']", cancellationToken);
            if (!string.IsNullOrWhiteSpace(description))
            {
                logger.LogInformationEvent("ashby", "job_description_extracted",
                    ("Selector", "[class*='_description']"),
                    ("Length", description.Length));
                return description;
            }

            // Fallback: try role-based selector
            description = await page.GetInnerTextAsync("[role='tabpanel']", cancellationToken);
            if (!string.IsNullOrWhiteSpace(description))
            {
                logger.LogInformationEvent("ashby", "job_description_extracted",
                    ("Selector", "[role='tabpanel']"),
                    ("Length", description.Length));
                return description;
            }

            logger.LogInformationEvent("ashby", "job_description_not_found");
            return null;
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent("ashby", "job_description_extraction_error",
                ("Error", ex.Message));
            return null;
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
        // Use JavaScript-based indexing (querySelectorAll[index]) instead of :nth-child which doesn't work with composite selectors
        var fieldSelector = AshbyStateSelectors.FieldEntry;

        return fieldType switch
        {
            FormFieldType.TextArea => await page.EvaluateAsync<string?>(
                $"document.querySelectorAll(\"{fieldSelector}\")[{fieldIndex}]?.querySelector(\"textarea\")?.value || ''", cancellationToken),
            FormFieldType.Select => await page.EvaluateAsync<string?>(
                $"document.querySelectorAll(\"{fieldSelector}\")[{fieldIndex}]?.querySelector(\"select\")?.value || ''", cancellationToken),
            FormFieldType.Radio => await GetRadioOrYesNoValueAsync(page, fieldSelector, fieldIndex, cancellationToken),
            FormFieldType.Checkbox => await page.EvaluateAsync<string?>(
                $"(() => {{ const field = document.querySelectorAll(\"{fieldSelector}\")[{fieldIndex}]; const checked = field?.querySelectorAll(\"input[type='checkbox']:checked\"); return checked?.length > 0 ? 'checked' : ''; }})()", cancellationToken),
            FormFieldType.Autocomplete => await page.EvaluateAsync<string?>(
                $"document.querySelectorAll(\"{fieldSelector}\")[{fieldIndex}]?.querySelector(\"input[role='combobox'], input[aria-autocomplete='list']\")?.value || ''", cancellationToken),
            _ => await page.EvaluateAsync<string?>(
                $"document.querySelectorAll(\"{fieldSelector}\")[{fieldIndex}]?.querySelector(\"input[type='text'], input[type='email'], input[type='tel'], input[type='url']\")?.value || ''", cancellationToken)
        };
    }

    private async Task<string?> GetRadioOrYesNoValueAsync(BrowserPage page, string fieldSelector, int fieldIndex, CancellationToken cancellationToken)
    {
        // Check for Yes/No button or radio using JavaScript with proper indexing
        return await page.EvaluateAsync<string?>(
            $@"(() => {{
                const field = document.querySelectorAll(""{fieldSelector}"")[{fieldIndex}];
                if (!field) return '';

                // Check for Yes/No buttons first
                const yesNoContainer = field.querySelector(""._yesno_17tft_149"");
                if (yesNoContainer) {{
                    const selected = field.querySelector(""._option_y2cw4_33[aria-pressed='true'], ._option_y2cw4_33._selected_y2cw4_53"");
                    return selected?.innerText?.trim() || '';
                }}

                // Standard radio buttons
                const checked = field.querySelector(""input[type='radio']:checked"");
                if (checked) {{
                    const label = document.querySelector(""label[for='"" + checked.id + ""']"");
                    return label?.innerText?.trim() || checked.value || '';
                }}

                return '';
            }})()", cancellationToken);
    }

    private async Task FillFieldAsync(BrowserPage page, int fieldIndex, FormFieldType fieldType, string value, CancellationToken cancellationToken)
    {
        var fieldSelector = AshbyStateSelectors.FieldEntry;

        switch (fieldType)
        {
            case FormFieldType.TextArea:
                await page.FillInsideNthAsync(fieldSelector, fieldIndex, "textarea", value, cancellationToken);
                break;
            case FormFieldType.Select:
                await page.SelectOptionInsideNthAsync(fieldSelector, fieldIndex, "select", value, cancellationToken);
                break;
            case FormFieldType.Radio:
                await FillRadioOrYesNoAsync(page, fieldSelector, fieldIndex, value, cancellationToken);
                break;
            case FormFieldType.Checkbox:
                await FillCheckboxAsync(page, fieldSelector, fieldIndex, value, cancellationToken);
                break;
            case FormFieldType.Autocomplete:
                await FillAutocompleteAsync(page, fieldSelector, fieldIndex, value, cancellationToken);
                break;
            default:
                // Text, Email, Tel, URL inputs - try each type
                var textInputSelector = "input[type='text'], input[type='email'], input[type='tel'], input[type='url'], input:not([type])";
                await page.FillInsideNthAsync(fieldSelector, fieldIndex, textInputSelector, value, cancellationToken);
                break;
        }
    }

    private async Task FillRadioOrYesNoAsync(BrowserPage page, string fieldSelector, int fieldIndex, string value, CancellationToken cancellationToken)
    {
        try
        {
            // Try Yes/No buttons first (using :has-text selector)
            var yesNoButtonSelector = $"button:has-text('{value}')";
            var yesNoCount = await page.CountNthAsync(fieldSelector, fieldIndex, "._yesno_17tft_149", cancellationToken);

            if (yesNoCount > 0)
            {
                await page.ClickInsideNthAsync(fieldSelector, fieldIndex, yesNoButtonSelector, cancellationToken);
            }
            else
            {
                // Standard radio - click on label that contains the value text
                var labelSelector = $"label:has-text('{value}')";
                await page.ClickInsideNthAsync(fieldSelector, fieldIndex, labelSelector, cancellationToken);
            }

            logger.LogInformationEvent("ashby", "radio_or_yesno_filled",
                ("FieldIndex", fieldIndex),
                ("Value", value));
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent("ashby", "radio_fill_error",
                ("FieldIndex", fieldIndex),
                ("Value", value),
                ("Error", ex.Message));
        }
    }

    private async Task FillCheckboxAsync(BrowserPage page, string fieldSelector, int fieldIndex, string value, CancellationToken cancellationToken)
    {
        var lowerValue = value.ToLowerInvariant().Trim();
        var isSimpleAffirmative = lowerValue is "yes" or "true" or "checked" or "1" or "si" or "sí" or "i agree" or "agree";

        try
        {
            if (isSimpleAffirmative)
            {
                // Single checkbox - click the first one
                await page.ClickInsideNthAsync(fieldSelector, fieldIndex, "input[type='checkbox']", cancellationToken);
            }
            else
            {
                // Multiple checkboxes - click each label that matches
                var valuesToSelect = value.Split(',').Select(v => v.Trim()).ToList();

                foreach (var optionValue in valuesToSelect)
                {
                    try
                    {
                        var labelSelector = $"label:has-text('{optionValue}')";
                        await page.ClickInsideNthAsync(fieldSelector, fieldIndex, labelSelector, cancellationToken);
                    }
                    catch
                    {
                        // Option not found, continue with others
                    }
                }
            }

            logger.LogInformationEvent("ashby", "checkbox_filled",
                ("FieldIndex", fieldIndex),
                ("Value", value));
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent("ashby", "checkbox_fill_error",
                ("FieldIndex", fieldIndex),
                ("Value", value),
                ("Error", ex.Message));
        }
    }

    private async Task FillAutocompleteAsync(BrowserPage page, string fieldSelector, int fieldIndex, string value, CancellationToken cancellationToken)
    {
        var comboboxSelector = "input[role='combobox'], input[aria-autocomplete='list']";
        var escapedValue = value.Replace("'", "\\'");

        try
        {
            // Step 1: Click on the input to focus and potentially open dropdown
            await page.ClickInsideNthAsync(fieldSelector, fieldIndex, comboboxSelector, cancellationToken);
            await page.WaitAsync(200, cancellationToken);

            // Step 2: Fill the value to trigger search/filter
            await page.FillInsideNthAsync(fieldSelector, fieldIndex, comboboxSelector, value, cancellationToken);

            // Wait for API response / dropdown to populate
            await page.WaitAsync(800, cancellationToken);

            // Step 3: Try to click matching option in the listbox (listbox is outside field element)
            var optionSelector = $"[role='listbox'] [role='option']:has-text('{escapedValue}')";
            var optionCount = await page.CountAsync(optionSelector, cancellationToken);

            if (optionCount > 0)
            {
                await page.ClickAsync(optionSelector, cancellationToken);
                logger.LogInformationEvent("ashby", "autocomplete_filled",
                    ("FieldIndex", fieldIndex),
                    ("Value", value),
                    ("MatchType", "exact"));
            }
            else
            {
                // No exact match, try first option (common for location searches)
                var firstOptionSelector = "[role='listbox'] [role='option']";
                var firstOptionCount = await page.CountAsync(firstOptionSelector, cancellationToken);

                if (firstOptionCount > 0)
                {
                    await page.ClickNthAsync(firstOptionSelector, 0, cancellationToken);
                    logger.LogInformationEvent("ashby", "autocomplete_filled",
                        ("FieldIndex", fieldIndex),
                        ("Value", value),
                        ("MatchType", "first_option"));
                }
                else
                {
                    // Leave the typed value - user can verify manually
                    logger.LogWarningEvent("ashby", "autocomplete_no_option_selected",
                        ("FieldIndex", fieldIndex),
                        ("Value", value),
                        ("Reason", "No options in dropdown"));
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent("ashby", "autocomplete_fill_error",
                ("FieldIndex", fieldIndex),
                ("Value", value),
                ("Error", ex.Message));
        }
    }
}
