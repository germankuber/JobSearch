using JobSearch.Infrastructure.Logging;
using JobSearch.Infrastructure.Browser;

namespace JobSearch.Api.Services.Executors.ExternalJobSites;

public enum GreenhouseFormState
{
    Unknown,
    ApplicationFormPage,   // On application form, ready to fill
    Success,               // Application submitted successfully
    ValidationError,       // Form has validation errors
    AlreadyApplied,        // User has already applied to this job
    FormNotFound           // Could not find the application form
}

public static class GreenhouseStateSelectors
{
    // Application form selectors
    public const string FormContainer = "#application-form, #application_form, .application--form";
    public const string FieldEntry = ".field-wrapper";

    // Submit button
    public const string SubmitButton = ".application--submit button[type='submit'], button[type='submit'], input[type='submit']";

    // Success state selectors
    public const string SuccessContainer = "#application_confirmation, .confirmation, .application-confirmation";
    public const string ThankYouMessage = "h1:has-text('Thank you'), h2:has-text('Thank you'), h1:has-text('Application'), :has-text('Application received'), :has-text('successfully submitted')";

    // Error state selectors
    public const string ValidationError = ".field-error, .error-message, [data-error], .field--error, .form-error, [aria-invalid='true']";
    public const string FormError = ".flash-error, .application-error, .error-flash";

    // Already applied selectors
    public const string AlreadyAppliedMessage = ":has-text('already applied'), :has-text('previously applied'), :has-text('already submitted')";
}

public record GreenhouseFormStateResult(
    GreenhouseFormState State,
    string? Message = null,
    List<string>? ValidationErrors = null);

public class GreenhouseFormStateDetector(IStructuredLogger<GreenhouseFormStateDetector> logger)
{
    public async Task<GreenhouseFormStateResult> DetectStateAsync(BrowserPage page, CancellationToken cancellationToken)
    {
        // Check for success state first (highest priority after submission)
        if (await IsSuccessStateAsync(page, cancellationToken))
        {
            logger.LogInformationEvent("greenhouse_state", "success_detected");
            return new GreenhouseFormStateResult(GreenhouseFormState.Success, "Application submitted successfully");
        }

        // Check for already applied
        if (await IsAlreadyAppliedAsync(page, cancellationToken))
        {
            logger.LogInformationEvent("greenhouse_state", "already_applied_detected");
            return new GreenhouseFormStateResult(GreenhouseFormState.AlreadyApplied, "You have already applied to this job");
        }

        // Check for validation errors
        var validationErrors = await GetValidationErrorsAsync(page, cancellationToken);
        if (validationErrors.Count > 0)
        {
            logger.LogInformationEvent("greenhouse_state", "validation_errors_detected",
                ("ErrorCount", validationErrors.Count));
            return new GreenhouseFormStateResult(
                GreenhouseFormState.ValidationError,
                $"Form has {validationErrors.Count} validation errors",
                validationErrors);
        }

        // Check for application form
        var formCount = await page.CountAsync(GreenhouseStateSelectors.FormContainer, cancellationToken);
        if (formCount > 0)
        {
            logger.LogInformationEvent("greenhouse_state", "application_form_detected");
            return new GreenhouseFormStateResult(GreenhouseFormState.ApplicationFormPage, "On application form page");
        }

        // Unknown state
        var pageTitle = await page.GetTitleAsync(cancellationToken);
        logger.LogWarningEvent("greenhouse_state", "unknown_state",
            ("PageTitle", pageTitle));
        return new GreenhouseFormStateResult(GreenhouseFormState.Unknown, $"Unknown page state: {pageTitle}");
    }

    public async Task<bool> IsSuccessStateAsync(BrowserPage page, CancellationToken cancellationToken)
    {
        // Check for success container
        var successContainerCount = await page.CountAsync(GreenhouseStateSelectors.SuccessContainer, cancellationToken);
        if (successContainerCount > 0)
            return true;

        // Check for thank you message
        var thankYouCount = await page.CountAsync(GreenhouseStateSelectors.ThankYouMessage, cancellationToken);
        if (thankYouCount > 0)
            return true;

        // Check URL for confirmation indicators
        var currentUrl = await page.GetUrlAsync(cancellationToken);
        if (currentUrl.Contains("confirmation") || currentUrl.Contains("thank"))
            return true;

        return false;
    }

    public async Task<bool> IsAlreadyAppliedAsync(BrowserPage page, CancellationToken cancellationToken)
    {
        var alreadyAppliedCount = await page.CountAsync(GreenhouseStateSelectors.AlreadyAppliedMessage, cancellationToken);
        return alreadyAppliedCount > 0;
    }

    public async Task<List<string>> GetValidationErrorsAsync(BrowserPage page, CancellationToken cancellationToken)
    {
        var errors = new List<string>();

        // Get all validation error messages
        var errorCount = await page.CountAsync(GreenhouseStateSelectors.ValidationError, cancellationToken);
        if (errorCount > 0)
        {
            var errorTexts = await page.GetAllTextContentsAsync(GreenhouseStateSelectors.ValidationError, cancellationToken);
            errors.AddRange(errorTexts.Where(e => !string.IsNullOrWhiteSpace(e)));
        }

        // Check for form-level errors
        var formErrorCount = await page.CountAsync(GreenhouseStateSelectors.FormError, cancellationToken);
        if (formErrorCount > 0)
        {
            var formErrors = await page.GetAllTextContentsAsync(GreenhouseStateSelectors.FormError, cancellationToken);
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
                logger.LogInformationEvent("greenhouse_state", "success_wait_completed",
                    ("WaitTimeMs", i * 500));
                return true;
            }

            await page.WaitAsync(500, cancellationToken);
        }

        logger.LogWarningEvent("greenhouse_state", "success_wait_timeout",
            ("TimeoutMs", timeoutMs));
        return false;
    }
}
