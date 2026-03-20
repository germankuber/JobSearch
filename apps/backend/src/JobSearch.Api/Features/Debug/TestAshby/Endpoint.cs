using JobSearch.Infrastructure.Browser;
using JobSearch.Api.Services.Executors.ExternalJobSites;

namespace JobSearch.Api.Features.Debug.TestAshby;

public static class Endpoint
{
    public static void MapTestAshbyEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/debug/test-ashby", async (
            TestAshbyRequest request,
            IBrowserAutomation browser,
            AshbyFormExtractor extractor,
            AshbyFormStateDetector stateDetector,
            ILogger<AshbyJobApplicationHandler> logger) =>
        {
            var results = new List<string>();

            void Log(string message)
            {
                results.Add($"[{DateTime.Now:HH:mm:ss.fff}] {message}");
                logger.LogInformation("[TEST-ASHBY] {Message}", message);
            }

            try
            {
                Log($"Starting test for URL: {request.Url}");

                await using var page = await browser.NewPageAsync();
                Log("Browser page created");

                Log($"Navigating to: {request.Url}");
                await page.NavigateAsync(request.Url);
                await page.WaitAsync(3000);

                var currentUrl = await page.GetUrlAsync();
                Log($"Current URL after navigation: {currentUrl}");

                var pageTitle = await page.GetTitleAsync();
                Log($"Page title: {pageTitle}");

                // Check for Apply button
                var applyButtonCount = await page.CountAsync(AshbyStateSelectors.ApplyButton);
                Log($"Apply button count: {applyButtonCount}");

                if (applyButtonCount > 0)
                {
                    Log("Clicking Apply button...");
                    await page.ClickAsync(AshbyStateSelectors.ApplyButton);
                    await page.WaitAsync(2000);

                    currentUrl = await page.GetUrlAsync();
                    Log($"URL after clicking Apply: {currentUrl}");
                }

                // Check for form container
                var formContainerCount = await page.CountAsync(AshbyStateSelectors.FormContainer);
                Log($"Form container count: {formContainerCount}");

                if (formContainerCount == 0)
                {
                    Log("ERROR: Form container not found!");
                    return Results.Ok(new TestAshbyResponse(false, "Form container not found", results, []));
                }

                // Check for autofill section
                var autofillCount = await page.CountAsync(AshbyStateSelectors.AutofillRoot);
                Log($"Autofill section count: {autofillCount}");

                // Count field entries
                var fieldEntryCount = await page.CountAsync(AshbyStateSelectors.FieldEntry);
                Log($"Field entries found: {fieldEntryCount}");

                // Detect form state
                var state = await stateDetector.DetectStateAsync(page, default);
                Log($"Form state: {state.State} - {state.Message}");

                // Extract questions
                Log("Starting question extraction...");
                var questions = await extractor.ExtractFormQuestionsAsync(page, default);
                Log($"Questions extracted: {questions.Count}");

                var questionDetails = new List<ExtractedQuestionDetail>();
                foreach (var q in questions)
                {
                    var detail = new ExtractedQuestionDetail(
                        q.FieldIndex,
                        q.Question.QuestionText,
                        q.Question.FieldType.ToString(),
                        q.Question.IsRequired,
                        q.Question.Options);
                    questionDetails.Add(detail);
                    Log($"  [{q.FieldIndex}] {q.Question.FieldType}: {q.Question.QuestionText} (Required: {q.Question.IsRequired})");
                }

                Log("Test completed successfully!");

                return Results.Ok(new TestAshbyResponse(true, "Test completed", results, questionDetails));
            }
            catch (Exception ex)
            {
                Log($"EXCEPTION: {ex.GetType().Name}: {ex.Message}");
                Log($"Stack: {ex.StackTrace}");
                return Results.Ok(new TestAshbyResponse(false, ex.Message, results, []));
            }
        })
        .WithName("TestAshby")
        .WithTags("Debug")
        .Produces<TestAshbyResponse>();
}

public record TestAshbyRequest(string Url);

public record TestAshbyResponse(
    bool Success,
    string Message,
    List<string> Logs,
    List<ExtractedQuestionDetail> Questions);

public record ExtractedQuestionDetail(
    int FieldIndex,
    string QuestionText,
    string FieldType,
    bool IsRequired,
    string? Options);
