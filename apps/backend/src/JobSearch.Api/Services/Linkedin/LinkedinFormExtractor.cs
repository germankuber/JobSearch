using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.Browser;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin;

public record FieldTypeDetectionResult(
    FormFieldType FieldType,
    List<string> Options);

public class LinkedinFormExtractor(IStructuredLogger<LinkedinFormExtractor> logger)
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
        // Get question text using InnerText to avoid duplicates from hidden elements
        var questionText = await GetQuestionTextAsync(page, index, cancellationToken);

        if (string.IsNullOrWhiteSpace(questionText))
        {
            logger.LogWarningEvent("linkedin", "no_label_found_for_form_element",
                ("Index", index));
            return null;
        }

        questionText = questionText.Trim();

        // Detect field type and extract options
        var detectionResult = await DetectFieldTypeAndOptionsAsync(page, index, cancellationToken);

        var formQuestion = new FormQuestion
        {
            QuestionText = questionText,
            QuestionHash = FormQuestion.ComputeQuestionHash(questionText),
            FieldType = detectionResult.FieldType,
            Options = detectionResult.Options.Count > 0 ? System.Text.Json.JsonSerializer.Serialize(detectionResult.Options) : null
        };

        logger.LogInformationEvent("linkedin", "extracted_question",
            ("QuestionText", questionText),
            ("FieldType", fieldType.ToString()),
            ("OptionsCount", options.Count));

        return formQuestion;
    }

    private static async Task<string?> GetQuestionTextAsync(
        BrowserPage page,
        int index,
        CancellationToken cancellationToken)
    {
        // Try 1: Standard form label
        var standardLabels = await page.GetAllInnerTextsNthAsync(
            LinkedinSelectors.FormElement, index, LinkedinSelectors.FormQuestionLabel, cancellationToken);
        var text = standardLabels.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l));

        // Try 2: Text input label
        if (string.IsNullOrWhiteSpace(text))
        {
            var textInputLabels = await page.GetAllInnerTextsNthAsync(
                LinkedinSelectors.FormElement, index, LinkedinSelectors.FormTextInputLabel, cancellationToken);
            text = textInputLabels.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l));
        }

        // Try 3: Any label element as fallback
        if (string.IsNullOrWhiteSpace(text))
        {
            var allLabels = await page.GetAllInnerTextsNthAsync(
                LinkedinSelectors.FormElement, index, "label", cancellationToken);
            text = allLabels.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l));
        }

        return text;
    }

    private static async Task<FieldTypeDetectionResult> DetectFieldTypeAndOptionsAsync(
        BrowserPage page,
        int index,
        CancellationToken cancellationToken)
    {
        // Check for select dropdown
        var selectCount = await page.CountNthAsync(
            LinkedinSelectors.FormElement, index, LinkedinSelectors.FormSelect, cancellationToken);
        if (selectCount > 0)
        {
            var selectOptions = await page.GetAllTextContentsNthAsync(
                LinkedinSelectors.FormElement, index,
                $"{LinkedinSelectors.FormSelect} {LinkedinSelectors.FormSelectOption}", cancellationToken);
            var filteredOptions = selectOptions
                .Where(o => !string.IsNullOrWhiteSpace(o) && o != "Select an option")
                .ToList();
            return new FieldTypeDetectionResult(FormFieldType.Select, filteredOptions);
        }

        // Check for text input
        var textInputCount = await page.CountNthAsync(
            LinkedinSelectors.FormElement, index, LinkedinSelectors.FormTextInput, cancellationToken);
        if (textInputCount > 0)
        {
            return new FieldTypeDetectionResult(FormFieldType.Text, []);
        }

        // Check for textarea
        var textAreaCount = await page.CountNthAsync(
            LinkedinSelectors.FormElement, index, LinkedinSelectors.FormTextArea, cancellationToken);
        if (textAreaCount > 0)
        {
            return new FieldTypeDetectionResult(FormFieldType.TextArea, []);
        }

        // Check for radio buttons
        var radioCount = await page.CountNthAsync(
            LinkedinSelectors.FormElement, index, LinkedinSelectors.FormRadio, cancellationToken);
        if (radioCount > 0)
        {
            var radioOptions = await page.GetAllInnerTextsNthAsync(
                LinkedinSelectors.FormElement, index, "label", cancellationToken);
            var filteredOptions = radioOptions.Where(o => !string.IsNullOrWhiteSpace(o)).ToList();
            return new FieldTypeDetectionResult(FormFieldType.Radio, filteredOptions);
        }

        // Check for checkboxes
        var checkboxCount = await page.CountNthAsync(
            LinkedinSelectors.FormElement, index, LinkedinSelectors.FormCheckbox, cancellationToken);
        if (checkboxCount > 0)
        {
            var checkboxOptions = await page.GetAllInnerTextsNthAsync(
                LinkedinSelectors.FormElement, index, "label", cancellationToken);
            var filteredOptions = checkboxOptions.Where(o => !string.IsNullOrWhiteSpace(o)).ToList();
            return new FieldTypeDetectionResult(FormFieldType.Checkbox, filteredOptions);
        }

        return new FieldTypeDetectionResult(FormFieldType.Unknown, []);
    }
}
