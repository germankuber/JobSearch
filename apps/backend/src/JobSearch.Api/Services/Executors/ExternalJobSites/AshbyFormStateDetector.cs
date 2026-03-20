using JobSearch.Infrastructure.Logging;
using JobSearch.Infrastructure.Browser;

namespace JobSearch.Api.Services.Executors.ExternalJobSites;

public enum AshbyFormState
{
    Unknown,
    JobPostingPage,        // On job posting, needs to click "Apply" button
    ApplicationFormPage,   // On application form, ready to fill
    Success,               // Application submitted successfully
    ValidationError,       // Form has validation errors
    AlreadyApplied,        // User has already applied to this job
    FormNotFound           // Could not find the application form
}

public static class AshbyStateSelectors
{
    // Job posting page selectors
    public const string ApplyButton = "a button, button:has-text('Apply for this Job'), button:has-text('Apply')";

    // Application form page selectors
    public const string FormContainer = "div.ashby-application-form-container";
    public const string FieldEntry = ".ashby-application-form-field-entry, ._fieldEntry_17tft_29";
    public const string SubmitButton = "button.ashby-application-form-submit-button";

    // Autofill selectors
    public const string AutofillRoot = ".ashby-application-form-autofill-input-root";
    public const string AutofillFileInput = ".ashby-application-form-autofill-input-root input[type='file']";
    public const string AutofillPendingState = ".ashby-application-form-autofill-input-pending-layer[data-state='visible']";

    // Success state selectors
    public const string SuccessContainer = ".ashby-application-form-success-container";
    public const string SuccessHighlight = "[data-highlight='positive']";
    public const string SuccessHeading = "h2:has-text('Success')";
    public const string ThankYouMessage = "h1:has-text('Thank you'), h2:has-text('Thank you'), h1:has-text('Application submitted'), h2:has-text('Application submitted')";

    // Error state selectors
    public const string ValidationError = ".ashby-application-form-field-error, [role='alert'], .error-message";
    public const string FormError = ".ashby-application-form-error";

    // Already applied selectors
    public const string AlreadyAppliedMessage = ":has-text('already applied'), :has-text('previously applied')";
}

public record AshbyFormStateResult(
    AshbyFormState State,
    string? Message = null,
    List<string>? ValidationErrors = null);

public class AshbyFormStateDetector(IStructuredLogger<AshbyFormStateDetector> logger)
{
    public async Task<AshbyFormStateResult> DetectStateAsync(BrowserPage page, CancellationToken cancellationToken)
    {
        // Check for success state first (highest priority after submission)
        if (await IsSuccessStateAsync(page, cancellationToken))
        {
            logger.LogInformationEvent("ashby_state", "success_detected");
            return new AshbyFormStateResult(AshbyFormState.Success, "Application submitted successfully");
        }

        // Check for already applied
        if (await IsAlreadyAppliedAsync(page, cancellationToken))
        {
            logger.LogInformationEvent("ashby_state", "already_applied_detected");
            return new AshbyFormStateResult(AshbyFormState.AlreadyApplied, "You have already applied to this job");
        }

        // Check for validation errors
        var validationErrors = await GetValidationErrorsAsync(page, cancellationToken);
        if (validationErrors.Count > 0)
        {
            logger.LogInformationEvent("ashby_state", "validation_errors_detected",
                ("ErrorCount", validationErrors.Count));
            return new AshbyFormStateResult(
                AshbyFormState.ValidationError,
                $"Form has {validationErrors.Count} validation errors",
                validationErrors);
        }

        // Check for application form
        var formCount = await page.CountAsync(AshbyStateSelectors.FormContainer, cancellationToken);
        if (formCount > 0)
        {
            logger.LogInformationEvent("ashby_state", "application_form_detected");
            return new AshbyFormStateResult(AshbyFormState.ApplicationFormPage, "On application form page");
        }

        // Check for job posting page (has Apply button)
        var applyButtonCount = await page.CountAsync(AshbyStateSelectors.ApplyButton, cancellationToken);
        if (applyButtonCount > 0)
        {
            logger.LogInformationEvent("ashby_state", "job_posting_detected");
            return new AshbyFormStateResult(AshbyFormState.JobPostingPage, "On job posting page");
        }

        // Unknown state
        var pageTitle = await page.GetTitleAsync(cancellationToken);
        logger.LogWarningEvent("ashby_state", "unknown_state",
            ("PageTitle", pageTitle));
        return new AshbyFormStateResult(AshbyFormState.Unknown, $"Unknown page state: {pageTitle}");
    }

    public async Task<bool> IsSuccessStateAsync(BrowserPage page, CancellationToken cancellationToken)
    {
        // Check for success container
        var successContainerCount = await page.CountAsync(AshbyStateSelectors.SuccessContainer, cancellationToken);
        if (successContainerCount > 0)
            return true;

        // Check for positive highlight
        var positiveHighlightCount = await page.CountAsync(AshbyStateSelectors.SuccessHighlight, cancellationToken);
        if (positiveHighlightCount > 0)
            return true;

        // Check for success heading
        var successHeadingCount = await page.CountAsync(AshbyStateSelectors.SuccessHeading, cancellationToken);
        if (successHeadingCount > 0)
            return true;

        // Check for thank you message
        var thankYouCount = await page.CountAsync(AshbyStateSelectors.ThankYouMessage, cancellationToken);
        return thankYouCount > 0;
    }

    public async Task<bool> IsAlreadyAppliedAsync(BrowserPage page, CancellationToken cancellationToken)
    {
        var alreadyAppliedCount = await page.CountAsync(AshbyStateSelectors.AlreadyAppliedMessage, cancellationToken);
        return alreadyAppliedCount > 0;
    }

    public async Task<List<string>> GetValidationErrorsAsync(BrowserPage page, CancellationToken cancellationToken)
    {
        var errors = new List<string>();

        // Get all validation error messages
        var errorCount = await page.CountAsync(AshbyStateSelectors.ValidationError, cancellationToken);
        if (errorCount > 0)
        {
            var errorTexts = await page.GetAllTextContentsAsync(AshbyStateSelectors.ValidationError, cancellationToken);
            errors.AddRange(errorTexts.Where(e => !string.IsNullOrWhiteSpace(e)));
        }

        // Check for form-level errors
        var formErrorCount = await page.CountAsync(AshbyStateSelectors.FormError, cancellationToken);
        if (formErrorCount > 0)
        {
            var formErrors = await page.GetAllTextContentsAsync(AshbyStateSelectors.FormError, cancellationToken);
            errors.AddRange(formErrors.Where(e => !string.IsNullOrWhiteSpace(e)));
        }

        return errors.Distinct().ToList();
    }

    public async Task<bool> WaitForSuccessAsync(BrowserPage page, int timeoutMs, CancellationToken cancellationToken)
    {
        var iterations = timeoutMs / 500;
        for (var i = 0; i < iterations; i++)
        {
            if (await IsSuccessStateAsync(page, cancellationToken))
            {
                logger.LogInformationEvent("ashby_state", "success_wait_completed",
                    ("WaitTimeMs", i * 500));
                return true;
            }

            await page.WaitAsync(500, cancellationToken);
        }

        logger.LogWarningEvent("ashby_state", "success_wait_timeout",
            ("TimeoutMs", timeoutMs));
        return false;
    }
}
