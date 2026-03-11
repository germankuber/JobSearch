using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.Browser;
using JobSearch.Api.Services.Linkedin.FieldDetectors;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin;

public record FieldTypeDetectionResult(
    FormFieldType FieldType,
    List<string> Options);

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

        var formQuestion = new FormQuestion
        {
            QuestionText = questionText,
            QuestionHash = FormQuestion.ComputeQuestionHash(questionText),
            FieldType = detectionResult.FieldType,
            Options = detectionResult.Options.Count > 0
                ? System.Text.Json.JsonSerializer.Serialize(detectionResult.Options)
                : null
        };

        logger.LogInformationEvent("linkedin", "extracted_question",
            ("QuestionText", questionText),
            ("FieldType", detectionResult.FieldType.ToString()),
            ("OptionsCount", detectionResult.Options.Count));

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
