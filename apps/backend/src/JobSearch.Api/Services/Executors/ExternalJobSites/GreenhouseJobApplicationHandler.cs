using JobSearch.Infrastructure.Logging;
using JobSearch.Infrastructure.Browser;
using JobSearch.Api.Services.Storage;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Services.Executors.ExternalJobSites;

public class GreenhouseJobApplicationHandler(
    ApplicationDbContext dbContext,
    GreenhouseFormExtractor formExtractor,
    GreenhouseFormStateDetector stateDetector,
    IBlobStorageService blobStorageService,
    IStructuredLogger<GreenhouseJobApplicationHandler> logger) : IExternalJobApplicationHandler
{
    private const string ResumeContainerName = "resumes";
    private static readonly string[] PossibleResumeExtensions = [".pdf", ".doc", ".docx"];

    public string Domain => "job-boards.greenhouse.io";

    public async Task<ExternalApplicationResult> ApplyAsync(BrowserPage page, ExternalApplicationContext context, CancellationToken cancellationToken)
    {
        logger.LogInformationEvent("greenhouse", ">>> APPLY_ASYNC_START <<<",
            ("SourceUrl", context.SourceUrl),
            ("ExternalUrl", context.JobUrl),
            ("ConfigurationId", context.ConfigurationId),
            ("ProcessId", context.ProcessId),
            ("JobTitle", context.JobTitle ?? "null"),
            ("Company", context.Company ?? "null"));

        try
        {
            logger.LogInformationEvent("greenhouse", "step_1_check_existing_job");

            var urlHash = AppliedJob.ComputeUrlHash(context.SourceUrl);
            logger.LogInformationEvent("greenhouse", "url_hash_computed",
                ("UrlHash", urlHash));

            var existingJob = await dbContext.AppliedJobs
                .FirstOrDefaultAsync(aj => aj.UrlHash == urlHash, cancellationToken);

            logger.LogInformationEvent("greenhouse", "existing_job_check",
                ("Found", existingJob != null),
                ("Status", existingJob?.Status.ToString() ?? "N/A"));

            if (existingJob?.Status == AppliedJobStatus.Applied ||
                existingJob?.Status == AppliedJobStatus.AlreadyApplied)
            {
                logger.LogInformationEvent("greenhouse", "EARLY_RETURN_already_applied",
                    ("SourceUrl", context.SourceUrl),
                    ("Status", existingJob.Status.ToString()));

                return new ExternalApplicationResult(
                    true,
                    AlreadyApplied: true,
                    AppliedJob: existingJob,
                    Message: $"Already applied to this job on {existingJob.AppliedAt:yyyy-MM-dd}");
            }

            logger.LogInformationEvent("greenhouse", "step_2_wait_for_page_load");
            await page.WaitAsync(2000, cancellationToken);

            var currentUrl = await page.GetUrlAsync(cancellationToken);
            logger.LogInformationEvent("greenhouse", "page_loaded",
                ("Url", currentUrl));

            logger.LogInformationEvent("greenhouse", "step_3_check_form_container");

            var formCount = await page.CountAsync(GreenhouseStateSelectors.FormContainer, cancellationToken);
            logger.LogInformationEvent("greenhouse", "form_container_count",
                ("FormContainerCount", formCount));

            if (formCount == 0)
            {
                var pageTitle = await page.GetTitleAsync(cancellationToken);
                logger.LogWarningEvent("greenhouse", "EARLY_RETURN_form_not_found",
                    ("Url", currentUrl),
                    ("PageTitle", pageTitle));
                return new ExternalApplicationResult(false, Error: "Application form not found");
            }

            logger.LogInformationEvent("greenhouse", "step_4_try_resume_upload");
            await TryUploadResumeAsync(page, cancellationToken);

            logger.LogInformationEvent("greenhouse", "step_4b_extract_job_description");
            var jobDescription = await ExtractJobDescriptionAsync(page, cancellationToken);

            logger.LogInformationEvent("greenhouse", "step_5_extract_questions");
            var extractedQuestions = await formExtractor.ExtractFormQuestionsAsync(page, cancellationToken);
            logger.LogInformationEvent("greenhouse", "questions_extracted",
                ("Count", extractedQuestions.Count));

            if (extractedQuestions.Count == 0)
            {
                logger.LogWarningEvent("greenhouse", "EARLY_RETURN_no_questions_found");
                return new ExternalApplicationResult(
                    true,
                    Message: "No questions found in form (may only have file uploads)");
            }

            logger.LogInformationEvent("greenhouse", "step_6_check_db_for_answers");

            var questionHashes = extractedQuestions.Select(q => q.Question.QuestionHash).ToList();
            var dbQuestions = await dbContext.FormQuestions
                .Where(q => questionHashes.Contains(q.QuestionHash))
                .ToListAsync(cancellationToken);

            logger.LogInformationEvent("greenhouse", "db_questions_found",
                ("Count", dbQuestions.Count));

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

            logger.LogInformationEvent("greenhouse", "answer_analysis",
                ("TotalExtracted", extractedQuestions.Count),
                ("FoundInDb", dbQuestions.Count),
                ("AnsweredInDb", answeredQuestions.Count),
                ("UnansweredCount", unansweredQuestions.Count));

            if (unansweredQuestions.Count > 0)
            {
                logger.LogInformationEvent("greenhouse", "step_7_has_unanswered_questions",
                    ("Count", unansweredQuestions.Count));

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
                        ProcessId = context.ProcessId,
                        JobDescription = jobDescription
                    };
                    dbContext.AppliedJobs.Add(appliedJob);
                    await dbContext.SaveChangesAsync(cancellationToken);

                    logger.LogInformationEvent("greenhouse", "applied_job_created",
                        ("Id", appliedJob.Id),
                        ("Status", "NeedsAnswers"),
                        ("HasJobDescription", jobDescription != null));
                }
                else
                {
                    appliedJob.Status = AppliedJobStatus.NeedsAnswers;
                    // Update job description if we have it and it was missing
                    if (jobDescription != null && string.IsNullOrEmpty(appliedJob.JobDescription))
                    {
                        appliedJob.JobDescription = jobDescription;
                    }
                    await dbContext.SaveChangesAsync(cancellationToken);
                }

                // Save unanswered questions and link to AppliedJob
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

                        logger.LogInformationEvent("greenhouse", "question_saved_to_db",
                            ("Id", question.Id),
                            ("QuestionText", question.QuestionText));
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

                logger.LogInformationEvent("greenhouse", "RETURN_needs_answers",
                    ("AppliedJobId", appliedJob.Id),
                    ("TotalUnanswered", unansweredQuestions.Count));

                return new ExternalApplicationResult(
                    true,
                    NeedsAnswers: true,
                    AppliedJob: appliedJob,
                    Message: $"Form has {unansweredQuestions.Count} questions that need answers");
            }

            // All questions have answers - fill the form
            logger.LogInformationEvent("greenhouse", "step_8_all_questions_have_answers");

            var filledCount = 0;
            foreach (var extracted in extractedQuestions)
            {
                var question = extracted.Question;
                var inputId = extracted.InputId;

                if (!answeredQuestions.TryGetValue(question.QuestionHash, out var answer))
                    continue;

                if (string.IsNullOrEmpty(inputId))
                {
                    logger.LogWarningEvent("greenhouse", "field_skip_no_input_id",
                        ("QuestionText", question.QuestionText));
                    continue;
                }

                try
                {
                    await FillFieldByIdAsync(page, inputId, question.FieldType, answer, cancellationToken);
                    filledCount++;
                    logger.LogInformationEvent("greenhouse", "field_filled",
                        ("QuestionText", question.QuestionText),
                        ("InputId", inputId));

                    await page.WaitAsync(200, cancellationToken);
                }
                catch (Exception ex)
                {
                    logger.LogWarningEvent("greenhouse", "field_fill_error",
                        ("QuestionText", question.QuestionText),
                        ("InputId", inputId),
                        ("Error", ex.Message));
                }
            }

            logger.LogInformationEvent("greenhouse", "form_fill_completed",
                ("FilledCount", filledCount));

            // Click submit button
            var submitButtonCount = await page.CountAsync(GreenhouseStateSelectors.SubmitButton, cancellationToken);
            if (submitButtonCount == 0)
            {
                logger.LogWarningEvent("greenhouse", "submit_button_not_found");
                return new ExternalApplicationResult(
                    true,
                    Message: $"Form filled but submit button not found. {filledCount} fields filled.");
            }

            logger.LogInformationEvent("greenhouse", "clicking_submit_button");
            await page.ClickAsync(GreenhouseStateSelectors.SubmitButton, cancellationToken);

            // Wait for success state
            var successDetected = await stateDetector.WaitForSuccessAsync(page, 10000, cancellationToken);

            if (!successDetected)
            {
                var stateResult = await stateDetector.DetectStateAsync(page, cancellationToken);

                if (stateResult.State == GreenhouseFormState.ValidationError)
                {
                    logger.LogWarningEvent("greenhouse", "validation_errors_after_submit",
                        ("Errors", string.Join("; ", stateResult.ValidationErrors ?? [])));
                    return new ExternalApplicationResult(
                        false,
                        Error: $"Form has validation errors: {string.Join(", ", stateResult.ValidationErrors ?? [])}");
                }

                return new ExternalApplicationResult(
                    true,
                    Message: "Form submitted but confirmation not detected. Please verify manually.");
            }

            logger.LogInformationEvent("greenhouse", "application_submitted_successfully");

            // Save the AppliedJob with status Applied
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

            logger.LogInformationEvent("greenhouse", "applied_job_saved",
                ("JobTitle", context.JobTitle ?? "Unknown"),
                ("AppliedJobId", savedJob.Id));

            return new ExternalApplicationResult(
                true,
                Applied: true,
                AppliedJob: savedJob,
                Message: $"Application submitted successfully. {filledCount} fields filled.");
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, "greenhouse", ">>> EXCEPTION_IN_APPLY_ASYNC <<<",
                ("ExceptionType", ex.GetType().Name),
                ("Message", ex.Message));
            return new ExternalApplicationResult(false, Error: ex.Message);
        }
    }

    private async Task TryUploadResumeAsync(BrowserPage page, CancellationToken cancellationToken)
    {
        try
        {
            // Check if file input exists
            var fileInputCount = await page.CountAsync("input[type='file']", cancellationToken);
            if (fileInputCount == 0)
            {
                logger.LogInformationEvent("greenhouse", "no_file_input_found");
                return;
            }

            // Find the resume in blob storage
            byte[]? resumeContent = null;
            string? resumeBlobName = null;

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
                logger.LogInformationEvent("greenhouse", "resume_upload_skipped",
                    ("Reason", "No resume found in storage"));
                return;
            }

            logger.LogInformationEvent("greenhouse", "resume_found",
                ("BlobName", resumeBlobName),
                ("Size", resumeContent.Length));

            // Upload to the first file input (usually resume)
            await page.SetInputFilesAsync("input[type='file']", resumeContent, resumeBlobName, cancellationToken);

            logger.LogInformationEvent("greenhouse", "resume_uploaded");

            // Wait for upload to process
            await page.WaitAsync(2000, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent("greenhouse", "resume_upload_error",
                ("Error", ex.Message));
        }
    }

    private async Task<string?> ExtractJobDescriptionAsync(BrowserPage page, CancellationToken cancellationToken)
    {
        try
        {
            // Greenhouse job description is in div.job__description or div.job__description.body
            var description = await page.GetInnerTextAsync("div.job__description", cancellationToken);
            if (!string.IsNullOrWhiteSpace(description))
            {
                logger.LogInformationEvent("greenhouse", "job_description_extracted",
                    ("Length", description.Length));
                return description;
            }

            // Fallback: try other common selectors
            description = await page.GetInnerTextAsync("[data-automation='job-description']", cancellationToken);
            if (!string.IsNullOrWhiteSpace(description))
            {
                logger.LogInformationEvent("greenhouse", "job_description_extracted_fallback",
                    ("Length", description.Length));
                return description;
            }

            logger.LogInformationEvent("greenhouse", "job_description_not_found");
            return null;
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent("greenhouse", "job_description_extraction_error",
                ("Error", ex.Message));
            return null;
        }
    }

    private async Task FillFieldByIdAsync(BrowserPage page, string inputId, FormFieldType fieldType, string value, CancellationToken cancellationToken)
    {
        var selector = $"#{inputId}";

        switch (fieldType)
        {
            case FormFieldType.TextArea:
                await page.FillAsync(selector, value, cancellationToken);
                break;

            case FormFieldType.Select:
                // Greenhouse uses react-select, need to click, fill, and press Enter
                await page.ClickAsync(selector, cancellationToken);
                await page.WaitAsync(100, cancellationToken);
                await page.FillAsync(selector, value, cancellationToken);
                await page.WaitAsync(200, cancellationToken);
                // Press Enter to select the first option
                await page.PressKeyAsync(selector, "Enter", cancellationToken);
                break;

            case FormFieldType.Radio:
                // Find the radio button with matching value and click its label
                var radioLabelSelector = $"label:has-text('{value}')";
                await page.ClickAsync(radioLabelSelector, cancellationToken);
                break;

            case FormFieldType.Checkbox:
                var lowerValue = value.ToLowerInvariant().Trim();
                var isSimpleAffirmative = lowerValue is "yes" or "true" or "checked" or "1" or "si" or "sí" or "i agree" or "agree";

                if (isSimpleAffirmative)
                {
                    await page.ClickAsync(selector, cancellationToken);
                }
                else
                {
                    var checkboxLabelSelector = $"label:has-text('{value}')";
                    await page.ClickAsync(checkboxLabelSelector, cancellationToken);
                }
                break;

            default:
                // Text input - just fill it directly
                await page.FillAsync(selector, value, cancellationToken);
                break;
        }
    }
}
