using JobSearch.Infrastructure.Logging;
using JobSearch.Infrastructure.Browser;
using JobSearch.Api.Services.Linkedin.FieldDetectors;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin;

public record FieldTypeDetectionResult(
    FormFieldType FieldType,
    List<string> Options);

public record ValidationErrorInfo(
    string QuestionHash,
    string QuestionText,
    string ErrorMessage);

public class LinkedinFormExtractor(
    FieldTypeDetectorChain fieldTypeDetectorChain,
    IStructuredLogger<LinkedinFormExtractor> logger)
{
    public async Task<List<FormQuestion>> ExtractFormQuestionsAsync(
        BrowserPage page,
        CancellationToken cancellationToken)
    {
        var questions = new List<FormQuestion>();

        var formElementCount = await page.CountAsync(LinkedinSelectors.FormElement, cancellationToken);
        logger.LogInformationEvent("linkedin", "extracting_form_questions",
            ("FormElementCount", formElementCount));

        for (var i = 0; i < formElementCount; i++)
        {
            try
            {
                var question = await ExtractQuestionAtIndexAsync(page, i, cancellationToken);
                if (question != null)
                {
                    questions.Add(question);
                }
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

    private async Task<FormQuestion?> ExtractQuestionAtIndexAsync(
        BrowserPage page,
        int index,
        CancellationToken cancellationToken)
    {
        var questionText = await GetQuestionTextAsync(page, index, cancellationToken);

        if (string.IsNullOrWhiteSpace(questionText))
        {
            logger.LogWarningEvent("linkedin", "no_label_found_for_form_element",
                ("Index", index));
            return null;
        }

        questionText = CleanDuplicatedText(questionText.Trim());

        var detectionResult = await fieldTypeDetectorChain.DetectAsync(page, index, cancellationToken);
        var isRequired = await IsFieldRequiredAsync(page, index, questionText, cancellationToken);

        var formQuestion = new FormQuestion
        {
            QuestionText = questionText,
            QuestionHash = FormQuestion.ComputeQuestionHash(questionText),
            FieldType = detectionResult.FieldType,
            IsRequired = isRequired,
            Options = detectionResult.Options.Count > 0
                ? System.Text.Json.JsonSerializer.Serialize(detectionResult.Options)
                : null
        };

        logger.LogInformationEvent("linkedin", "extracted_question",
            ("QuestionText", questionText),
            ("FieldType", detectionResult.FieldType.ToString()),
            ("IsRequired", isRequired),
            ("OptionsCount", detectionResult.Options.Count));

        return formQuestion;
    }

    private async Task<bool> IsFieldRequiredAsync(
        BrowserPage page,
        int index,
        string questionText,
        CancellationToken cancellationToken)
    {
        // Check 1: Asterisk in label text (most common indicator)
        if (questionText.Contains('*'))
            return true;

        // Check 2: Required attribute on input elements within the form element
        var requiredInputCount = await page.CountNthAsync(
            LinkedinSelectors.FormElement, index,
            "input[required], select[required], textarea[required]",
            cancellationToken);
        if (requiredInputCount > 0)
            return true;

        // Check 3: aria-required attribute
        var ariaRequiredCount = await page.CountNthAsync(
            LinkedinSelectors.FormElement, index,
            "[aria-required='true']",
            cancellationToken);
        if (ariaRequiredCount > 0)
            return true;

        // Check 4: LinkedIn's required indicator class
        var requiredIndicatorCount = await page.CountNthAsync(
            LinkedinSelectors.FormElement, index,
            ".fb-form-element-required-indicator",
            cancellationToken);
        if (requiredIndicatorCount > 0)
            return true;

        return false;
    }

    private static async Task<string?> GetQuestionTextAsync(
        BrowserPage page,
        int index,
        CancellationToken cancellationToken)
    {
        // Try 1: Standard form label (for selects)
        var standardLabels = await page.GetAllInnerTextsNthAsync(
            LinkedinSelectors.FormElement, index, LinkedinSelectors.FormQuestionLabel, cancellationToken);
        var text = standardLabels.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l));

        // Try 2: Radio button label
        if (string.IsNullOrWhiteSpace(text))
        {
            var radioLabels = await page.GetAllInnerTextsNthAsync(
                LinkedinSelectors.FormElement, index, LinkedinSelectors.FormRadioLabel, cancellationToken);
            text = radioLabels.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l));
        }

        // Try 3: Checkbox label
        if (string.IsNullOrWhiteSpace(text))
        {
            var checkboxLabels = await page.GetAllInnerTextsNthAsync(
                LinkedinSelectors.FormElement, index, LinkedinSelectors.FormCheckboxLabel, cancellationToken);
            text = checkboxLabels.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l));
        }

        // Try 4: Text input label
        if (string.IsNullOrWhiteSpace(text))
        {
            var textInputLabels = await page.GetAllInnerTextsNthAsync(
                LinkedinSelectors.FormElement, index, LinkedinSelectors.FormTextInputLabel, cancellationToken);
            text = textInputLabels.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l));
        }

        // Try 5: Legend element as fallback (common for fieldsets)
        if (string.IsNullOrWhiteSpace(text))
        {
            var legendLabels = await page.GetAllInnerTextsNthAsync(
                LinkedinSelectors.FormElement, index, "legend", cancellationToken);
            text = legendLabels.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l));
        }

        return text;
    }

    /// <summary>
    /// Extracts validation errors from form elements that have failed LinkedIn validation.
    /// Returns a list of question hashes and their error messages.
    /// </summary>
    public async Task<List<ValidationErrorInfo>> ExtractValidationErrorsAsync(
        BrowserPage page,
        CancellationToken cancellationToken)
    {
        var errors = new List<ValidationErrorInfo>();

        var errorCount = await page.CountAsync(LinkedinSelectors.FormElementWithError, cancellationToken);
        logger.LogInformationEvent("linkedin", "checking_validation_errors",
            ("ErrorCount", errorCount));

        if (errorCount == 0)
            return errors;

        for (var i = 0; i < errorCount; i++)
        {
            try
            {
                // Get the question text from the form element with error
                var questionText = await GetQuestionTextFromErrorElementAsync(page, i, cancellationToken);
                if (string.IsNullOrWhiteSpace(questionText))
                    continue;

                questionText = CleanDuplicatedText(questionText.Trim());

                // Get the error message
                var errorMessages = await page.GetAllInnerTextsNthAsync(
                    LinkedinSelectors.FormElementWithError, i,
                    LinkedinSelectors.FormErrorMessage,
                    cancellationToken);

                var errorMessage = errorMessages.FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))?.Trim()
                    ?? "Validation error";

                var questionHash = FormQuestion.ComputeQuestionHash(questionText);

                errors.Add(new ValidationErrorInfo(questionHash, questionText, errorMessage));

                logger.LogWarningEvent("linkedin", "validation_error_found",
                    ("QuestionText", questionText),
                    ("ErrorMessage", errorMessage));
            }
            catch (Exception ex)
            {
                logger.LogWarningEvent("linkedin", "error_extracting_validation_error",
                    ("Index", i),
                    ("Error", ex.Message));
            }
        }

        return errors;
    }

    private async Task<string?> GetQuestionTextFromErrorElementAsync(
        BrowserPage page,
        int index,
        CancellationToken cancellationToken)
    {
        // Try to get label text from form element with error
        var labelSelectors = new[]
        {
            LinkedinSelectors.FormQuestionLabel,
            LinkedinSelectors.FormTextInputLabel,
            LinkedinSelectors.FormRadioLabel,
            LinkedinSelectors.FormCheckboxLabel,
            "legend"
        };

        foreach (var selector in labelSelectors)
        {
            var labels = await page.GetAllInnerTextsNthAsync(
                LinkedinSelectors.FormElementWithError, index, selector, cancellationToken);
            var text = labels.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l));
            if (!string.IsNullOrWhiteSpace(text))
                return text;
        }

        return null;
    }

    private static string CleanDuplicatedText(string text)
    {
        if (string.IsNullOrEmpty(text) || text.Length < 2)
            return text;

        // Check if text is duplicated with newline (e.g., "Phone country code\nPhone country code")
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length == 2 && lines[0].Trim() == lines[1].Trim())
            return lines[0].Trim();

        // Check if text is exactly duplicated without separator (e.g., "Phone country codePhone country code")
        if (text.Length % 2 == 0)
        {
            var half = text.Length / 2;
            var firstHalf = text[..half];
            var secondHalf = text[half..];

            if (firstHalf == secondHalf)
                return firstHalf;
        }

        return text;
    }
}
