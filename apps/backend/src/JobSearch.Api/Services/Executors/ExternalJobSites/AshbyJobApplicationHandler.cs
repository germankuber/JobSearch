using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.Browser;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Services.Executors.ExternalJobSites;

public static class AshbySelectors
{
    public const string ApplyForJobButton = "a button, button:has-text('Apply for this Job'), button:has-text('Apply')";
    public const string SubmitButton = "button.ashby-application-form-submit-button";
    public const string FormContainer = "div.ashby-application-form-container";
    public const string FieldEntry = "div.ashby-application-form-field-entry";
}

public class AshbyJobApplicationHandler(
    ApplicationDbContext dbContext,
    AshbyFormExtractor formExtractor,
    IStructuredLogger<AshbyJobApplicationHandler> logger) : IExternalJobApplicationHandler
{
    public string Domain => "jobs.ashbyhq.com";

    public async Task<ExternalApplicationResult> ApplyAsync(BrowserPage page, ExternalApplicationContext context, CancellationToken cancellationToken)
    {
        try
        {
            logger.LogInformationEvent("ashby", "starting_application");

            // Wait for page to load
            await page.WaitAsync(2000, cancellationToken);

            var currentUrl = await page.GetUrlAsync(cancellationToken);
            logger.LogInformationEvent("ashby", "page_loaded",
                ("Url", currentUrl));

            // Look for "Apply for this Job" button
            var applyButtonCount = await page.CountAsync(AshbySelectors.ApplyForJobButton, cancellationToken);
            logger.LogInformationEvent("ashby", "apply_button_check",
                ("Count", applyButtonCount));

            if (applyButtonCount > 0)
            {
                logger.LogInformationEvent("ashby", "clicking_apply_button");

                await page.ClickAsync(AshbySelectors.ApplyForJobButton, cancellationToken);
                await page.WaitAsync(2000, cancellationToken);

                var newUrl = await page.GetUrlAsync(cancellationToken);
                logger.LogInformationEvent("ashby", "apply_button_clicked",
                    ("NewUrl", newUrl));
            }

            // Now we should be on the application form page
            // Check if form exists
            var formCount = await page.CountAsync(AshbySelectors.FormContainer, cancellationToken);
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

            // Check field entries count before extraction
            var fieldEntryCount = await page.CountAsync(AshbySelectors.FieldEntry, cancellationToken);
            logger.LogInformationEvent("ashby", "field_entries_check",
                ("FieldEntryCount", fieldEntryCount));

            // Extract form questions
            var questions = await formExtractor.ExtractFormQuestionsAsync(page, cancellationToken);
            logger.LogInformationEvent("ashby", "questions_extracted",
                ("Count", questions.Count));

            if (questions.Count == 0)
            {
                return new ExternalApplicationResult(
                    true,
                    Message: "No questions found in form (may only have file uploads)");
            }

            // Check which questions we have answers for
            var questionHashes = questions.Select(q => q.QuestionHash).ToList();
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

            var unansweredQuestions = questions
                .Where(q => !handledHashes.Contains(q.QuestionHash))
                .ToList();

            logger.LogInformationEvent("ashby", "answer_check",
                ("TotalQuestions", questions.Count),
                ("AnsweredCount", answeredQuestions.Count),
                ("UnansweredCount", unansweredQuestions.Count));

            if (unansweredQuestions.Count > 0)
            {
                // Create or get the AppliedJob
                var urlHash = AppliedJob.ComputeUrlHash(context.JobUrl);
                var appliedJob = await dbContext.AppliedJobs
                    .FirstOrDefaultAsync(aj => aj.UrlHash == urlHash, cancellationToken);

                if (appliedJob == null)
                {
                    appliedJob = new AppliedJob
                    {
                        Url = context.JobUrl,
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
                foreach (var question in unansweredQuestions)
                {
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

            // All questions have answers - we could fill the form here
            // For now, just return success indicating we have all answers
            logger.LogInformationEvent("ashby", "all_questions_answered",
                ("Count", questions.Count));

            return new ExternalApplicationResult(
                true,
                Message: $"All {questions.Count} questions have answers. Ready to fill form.");
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, "ashby", "application_error");
            return new ExternalApplicationResult(false, Error: ex.Message);
        }
    }
}
