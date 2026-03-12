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
                    AppliedJob: appliedJob,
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
        var escapedValue = value.Replace("\\", "\\\\").Replace("\"", "\\\"").ToLowerInvariant();

        await page.EvaluateAsync(
            $@"(() => {{
                const field = document.querySelectorAll(""{fieldSelector}"")[{fieldIndex}];
                if (!field) return;

                // Check for Yes/No buttons first
                const yesNoContainer = field.querySelector(""._yesno_17tft_149"");
                if (yesNoContainer) {{
                    const buttons = field.querySelectorAll(""._option_y2cw4_33"");
                    const targetValue = ""{escapedValue}"";
                    for (const btn of buttons) {{
                        const btnText = btn.innerText?.trim()?.toLowerCase() || '';
                        if (btnText === targetValue || btnText.includes(targetValue) || targetValue.includes(btnText)) {{
                            btn.click();
                            return;
                        }}
                    }}
                    return;
                }}

                // Standard radio buttons
                const radios = field.querySelectorAll(""input[type='radio']"");
                const targetValue = ""{escapedValue}"";
                for (const radio of radios) {{
                    const label = document.querySelector(""label[for='"" + radio.id + ""']"");
                    const labelText = label?.innerText?.trim()?.toLowerCase() || '';
                    const radioValue = radio.value?.toLowerCase() || '';
                    if (labelText === targetValue || radioValue === targetValue || labelText.includes(targetValue) || targetValue.includes(labelText)) {{
                        radio.click();
                        return;
                    }}
                }}
            }})()", cancellationToken);

        logger.LogInformationEvent("ashby", "radio_or_yesno_filled",
            ("FieldIndex", fieldIndex),
            ("Value", value));
    }

    private async Task FillCheckboxAsync(BrowserPage page, string fieldSelector, int fieldIndex, string value, CancellationToken cancellationToken)
    {
        // Handle both single checkbox (yes/no/I agree) and multiple checkbox (LinkedIn, Google)
        var lowerValue = value.ToLowerInvariant().Trim();

        // Check if it's a simple yes/no/agree type
        var isSimpleAffirmative = lowerValue is "yes" or "true" or "checked" or "1" or "si" or "sí" or "i agree" or "agree";

        if (isSimpleAffirmative)
        {
            // Single checkbox - just check the first one
            await page.EvaluateAsync(
                $@"(() => {{
                    const field = document.querySelectorAll(""{fieldSelector}"")[{fieldIndex}];
                    const checkbox = field?.querySelector(""input[type='checkbox']"");
                    if (checkbox && !checkbox.checked) checkbox.click();
                }})()", cancellationToken);
        }
        else
        {
            // Multiple checkboxes - value is comma-separated list of options to select
            // e.g., "LinkedIn, Google" or "he/him/his, they/them/theirs"
            var escapedValue = value.Replace("\\", "\\\\").Replace("\"", "\\\"");

            await page.EvaluateAsync(
                $@"(() => {{
                    const field = document.querySelectorAll(""{fieldSelector}"")[{fieldIndex}];
                    if (!field) return;

                    const valuesToSelect = ""{escapedValue}"".split(',').map(v => v.trim().toLowerCase());
                    const checkboxes = field.querySelectorAll(""input[type='checkbox']"");

                    for (const checkbox of checkboxes) {{
                        const label = document.querySelector(""label[for='"" + checkbox.id + ""']"");
                        const labelText = label?.innerText?.trim()?.toLowerCase() || '';
                        const checkboxName = checkbox.name?.toLowerCase() || '';

                        // Check if this checkbox should be selected
                        for (const targetValue of valuesToSelect) {{
                            if (labelText === targetValue ||
                                checkboxName === targetValue ||
                                labelText.includes(targetValue) ||
                                targetValue.includes(labelText)) {{
                                if (!checkbox.checked) checkbox.click();
                                break;
                            }}
                        }}
                    }}
                }})()", cancellationToken);
        }

        logger.LogInformationEvent("ashby", "checkbox_filled",
            ("FieldIndex", fieldIndex),
            ("Value", value));
    }

    private async Task FillAutocompleteAsync(BrowserPage page, string fieldSelector, int fieldIndex, string value, CancellationToken cancellationToken)
    {
        var escapedValue = value.Replace("\\", "\\\\").Replace("\"", "\\\"");
        var lowerValue = escapedValue.ToLowerInvariant();

        // Step 1: Click on the input to focus and potentially open dropdown
        await page.EvaluateAsync(
            $@"(() => {{
                const field = document.querySelectorAll(""{fieldSelector}"")[{fieldIndex}];
                const input = field?.querySelector(""input[role='combobox'], input[aria-autocomplete='list']"");
                if (input) {{
                    input.click();
                    input.focus();
                }}
            }})()", cancellationToken);

        await page.WaitAsync(200, cancellationToken);

        // Step 2: Type the value to trigger search/filter (for dynamic autocompletes like Location)
        await page.EvaluateAsync(
            $@"(() => {{
                const field = document.querySelectorAll(""{fieldSelector}"")[{fieldIndex}];
                const input = field?.querySelector(""input[role='combobox'], input[aria-autocomplete='list']"");
                if (input) {{
                    input.value = ""{escapedValue}"";
                    input.dispatchEvent(new Event('input', {{ bubbles: true }}));
                    input.dispatchEvent(new Event('change', {{ bubbles: true }}));
                }}
            }})()", cancellationToken);

        // Wait for API response / dropdown to populate
        await page.WaitAsync(800, cancellationToken);

        // Step 3: Try to find and click matching option in the listbox
        var clicked = await page.EvaluateAsync<bool>(
            $@"(() => {{
                const field = document.querySelectorAll(""{fieldSelector}"")[{fieldIndex}];
                const input = field?.querySelector(""input[role='combobox'], input[aria-autocomplete='list']"");
                if (!input) return false;

                const ariaControls = input.getAttribute('aria-controls');
                if (!ariaControls) return false;

                const listbox = document.getElementById(ariaControls);
                if (!listbox) return false;

                const options = listbox.querySelectorAll(""[role='option']"");
                const targetValue = ""{lowerValue}"";

                // First try exact match
                for (const option of options) {{
                    const optionText = option.innerText?.trim()?.toLowerCase() || '';
                    if (optionText === targetValue) {{
                        option.click();
                        return true;
                    }}
                }}

                // Then try partial match
                for (const option of options) {{
                    const optionText = option.innerText?.trim()?.toLowerCase() || '';
                    if (optionText.includes(targetValue) || targetValue.includes(optionText)) {{
                        option.click();
                        return true;
                    }}
                }}

                // Click first option if available (common for location searches)
                if (options.length > 0) {{
                    const firstOption = options[0];
                    const firstText = firstOption.innerText?.trim() || '';
                    if (firstText.length > 0) {{
                        firstOption.click();
                        return true;
                    }}
                }}

                return false;
            }})()", cancellationToken);

        if (clicked)
        {
            logger.LogInformationEvent("ashby", "autocomplete_filled",
                ("FieldIndex", fieldIndex),
                ("Value", value));
        }
        else
        {
            // Leave the typed value - user can verify manually
            logger.LogWarningEvent("ashby", "autocomplete_no_option_selected",
                ("FieldIndex", fieldIndex),
                ("Value", value),
                ("Reason", "No matching option found in dropdown"));
        }
    }
}
