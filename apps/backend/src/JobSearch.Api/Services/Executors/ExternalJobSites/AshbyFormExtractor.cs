using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.Browser;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Executors.ExternalJobSites;

public record ExtractedFormQuestion(FormQuestion Question, int FieldIndex);

public static class AshbyFormSelectors
{
    public const string FieldEntry = "div.ashby-application-form-field-entry";
    public const string FieldLabel = "label.ashby-application-form-question-title";
    public const string RequiredIndicator = "._required_101oc_92";
    public const string TextInput = "input[type='text'], input[type='email'], input[type='tel'], input[type='url']";
    public const string TextArea = "textarea";
    public const string FileInput = "input[type='file']";
    public const string SelectInput = "select";
    public const string FormContainer = "div.ashby-application-form-container";
}

public class AshbyFormExtractor(IStructuredLogger<AshbyFormExtractor> logger)
{
    public async Task<List<ExtractedFormQuestion>> ExtractFormQuestionsAsync(BrowserPage page, CancellationToken cancellationToken)
    {
        var questions = new List<ExtractedFormQuestion>();

        var fieldCount = await page.CountAsync(AshbyFormSelectors.FieldEntry, cancellationToken);
        logger.LogInformationEvent("ashby_extractor", "fields_found",
            ("Count", fieldCount));

        for (var i = 0; i < fieldCount; i++)
        {
            try
            {
                var fieldSelector = $"{AshbyFormSelectors.FieldEntry}:nth-child({i + 1})";

                // Skip file inputs for now (resume upload)
                var fileCount = await page.CountAsync($"{fieldSelector} {AshbyFormSelectors.FileInput}", cancellationToken);
                if (fileCount > 0)
                {
                    logger.LogInformationEvent("ashby_extractor", "skipping_file_field",
                        ("Index", i));
                    continue;
                }

                // Get label text from within this specific field entry
                var labelTexts = await page.GetAllInnerTextsNthAsync(
                    AshbyFormSelectors.FieldEntry,
                    i,
                    AshbyFormSelectors.FieldLabel,
                    cancellationToken);

                logger.LogInformationEvent("ashby_extractor", "label_search_result",
                    ("Index", i),
                    ("LabelsFound", labelTexts.Count),
                    ("LabelValues", string.Join(" | ", labelTexts)));

                var labelText = labelTexts.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l))?.Trim();

                if (string.IsNullOrWhiteSpace(labelText))
                {
                    // Try alternative: get any text content from the field
                    var anyText = await page.GetTextContentAsync($"{fieldSelector}", cancellationToken);
                    logger.LogWarningEvent("ashby_extractor", "no_label_found",
                        ("Index", i),
                        ("FieldSelector", fieldSelector),
                        ("AnyTextInField", anyText?.Substring(0, Math.Min(100, anyText?.Length ?? 0)) ?? "null"));
                    continue;
                }

                // Check if required by looking at the label's class
                var labelClass = await page.GetAttributeAsync(
                    $"{fieldSelector} {AshbyFormSelectors.FieldLabel}",
                    "class",
                    cancellationToken);
                var isRequired = labelClass?.Contains("_required_") ?? false;

                // Determine field type using the same field selector
                var fieldType = await DetectFieldTypeAsync(page, fieldSelector, cancellationToken);

                var question = new FormQuestion
                {
                    QuestionText = labelText,
                    FieldType = fieldType,
                    IsRequired = isRequired,
                    Status = FormQuestionStatus.Pending
                };
                question.QuestionHash = FormQuestion.ComputeQuestionHash(question.QuestionText);

                questions.Add(new ExtractedFormQuestion(question, i));

                logger.LogInformationEvent("ashby_extractor", "question_extracted",
                    ("Label", labelText),
                    ("FieldType", fieldType.ToString()),
                    ("IsRequired", isRequired),
                    ("FieldIndex", i));
            }
            catch (Exception ex)
            {
                logger.LogWarningEvent("ashby_extractor", "field_extraction_error",
                    ("Index", i),
                    ("Error", ex.Message));
            }
        }

        return questions;
    }

    private async Task<FormFieldType> DetectFieldTypeAsync(BrowserPage page, string fieldSelector, CancellationToken cancellationToken)
    {
        // Check for textarea
        var textAreaCount = await page.CountAsync($"{fieldSelector} {AshbyFormSelectors.TextArea}", cancellationToken);
        if (textAreaCount > 0)
            return FormFieldType.TextArea;

        // Check for select
        var selectCount = await page.CountAsync($"{fieldSelector} {AshbyFormSelectors.SelectInput}", cancellationToken);
        if (selectCount > 0)
            return FormFieldType.Select;

        // Default to text input
        return FormFieldType.Text;
    }
}
