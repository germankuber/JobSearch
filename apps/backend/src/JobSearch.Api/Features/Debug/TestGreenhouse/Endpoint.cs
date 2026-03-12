using JobSearch.Api.Services.Browser;
using JobSearch.Api.Services.Executors.ExternalJobSites;

namespace JobSearch.Api.Features.Debug.TestGreenhouse;

public static class Endpoint
{
    public static void MapTestGreenhouseEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/debug/test-greenhouse", async (
            TestGreenhouseRequest request,
            IBrowserAutomation browser,
            GreenhouseFormExtractor extractor,
            GreenhouseFormStateDetector stateDetector,
            ILogger<GreenhouseJobApplicationHandler> logger) =>
        {
            var results = new List<string>();

            void Log(string message)
            {
                results.Add($"[{DateTime.Now:HH:mm:ss.fff}] {message}");
                logger.LogInformation("[TEST-GREENHOUSE] {Message}", message);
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

                // Check for form container
                var formContainerCount = await page.CountAsync(GreenhouseStateSelectors.FormContainer);
                Log($"Form container count: {formContainerCount}");

                if (formContainerCount == 0)
                {
                    Log("ERROR: Form container not found!");
                    return Results.Ok(new TestGreenhouseResponse(false, "Form container not found", results, []));
                }

                // Count field entries
                var fieldEntryCount = await page.CountAsync(GreenhouseStateSelectors.FieldEntry);
                Log($"Field entries found: {fieldEntryCount}");

                // Check for submit button
                var submitButtonCount = await page.CountAsync(GreenhouseStateSelectors.SubmitButton);
                Log($"Submit button count: {submitButtonCount}");

                // Check for file input (resume upload)
                var fileInputCount = await page.CountAsync("input[type='file']");
                Log($"File inputs found: {fileInputCount}");

                // Detect form state
                var state = await stateDetector.DetectStateAsync(page, default);
                Log($"Form state: {state.State} - {state.Message}");

                if (state.ValidationErrors?.Count > 0)
                {
                    foreach (var error in state.ValidationErrors)
                    {
                        Log($"  Validation error: {error}");
                    }
                }

                // Extract questions
                Log("Starting question extraction...");
                var questions = await extractor.ExtractFormQuestionsAsync(page, default);
                Log($"Questions extracted: {questions.Count}");

                var questionDetails = new List<ExtractedGreenhouseQuestionDetail>();
                foreach (var q in questions)
                {
                    var detail = new ExtractedGreenhouseQuestionDetail(
                        q.FieldIndex,
                        q.Question.QuestionText,
                        q.Question.FieldType.ToString(),
                        q.Question.IsRequired,
                        q.Question.Options);
                    questionDetails.Add(detail);
                    Log($"  [{q.FieldIndex}] {q.Question.FieldType}: {q.Question.QuestionText} (Required: {q.Question.IsRequired})");
                }

                Log("Test completed successfully!");

                return Results.Ok(new TestGreenhouseResponse(true, "Test completed", results, questionDetails));
            }
            catch (Exception ex)
            {
                Log($"EXCEPTION: {ex.GetType().Name}: {ex.Message}");
                Log($"Stack: {ex.StackTrace}");
                return Results.Ok(new TestGreenhouseResponse(false, ex.Message, results, []));
            }
        })
        .WithName("TestGreenhouse")
        .WithTags("Debug")
        .Produces<TestGreenhouseResponse>();
}

public record TestGreenhouseRequest(string Url);

public record TestGreenhouseResponse(
    bool Success,
    string Message,
    List<string> Logs,
    List<ExtractedGreenhouseQuestionDetail> Questions);

public record ExtractedGreenhouseQuestionDetail(
    int FieldIndex,
    string QuestionText,
    string FieldType,
    bool IsRequired,
    string? Options);
