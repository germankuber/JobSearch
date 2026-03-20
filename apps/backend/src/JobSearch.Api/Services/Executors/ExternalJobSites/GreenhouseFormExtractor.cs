using System.Text.Json;
using JobSearch.Infrastructure.Logging;
using JobSearch.Infrastructure.Browser;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Executors.ExternalJobSites;

public record ExtractedGreenhouseQuestion(FormQuestion Question, int FieldIndex, string? InputId = null);

public static class GreenhouseFormSelectors
{
    // Form container
    public const string FormContainer = "#application-form, #application_form, form[data-source='greenhouse']";

    // Field entries - Greenhouse uses .field-wrapper for each field
    public const string FieldEntry = ".field-wrapper";
    public const string FieldLabel = "label";
    public const string RequiredIndicator = "[aria-required='true']";

    // Input types
    public const string TextInput = "input.input__single-line, input[type='text'], input[type='email'], input[type='url'], input[type='number']";
    public const string TextArea = "textarea";
    public const string FileInput = "input[type='file']";
    public const string SelectInput = ".select-shell, .select__control, select";
    public const string RadioInput = "input[type='radio']";
    public const string CheckboxInput = "input[type='checkbox']";

    // Submit button
    public const string SubmitButton = "button[type='submit'], input[type='submit'], .application--submit button";

    // Success indicators
    public const string SuccessMessage = ".flash-success, .confirmation, #application_confirmation, .thank-you";
    public const string ThankYouHeading = "h1:has-text('Thank'), h2:has-text('Thank'), h1:has-text('Application'), h2:has-text('received')";

    // Error indicators
    public const string ValidationError = ".field-error, .error, [data-error], .field--error";
    public const string FormError = ".flash-error, .application-error";
}

public class GreenhouseFormExtractor(IStructuredLogger<GreenhouseFormExtractor> logger)
{
    public async Task<List<ExtractedGreenhouseQuestion>> ExtractFormQuestionsAsync(BrowserPage page, CancellationToken cancellationToken)
    {
        logger.LogInformationEvent("greenhouse_extractor", ">>> EXTRACT_START <<<");

        var questions = new List<ExtractedGreenhouseQuestion>();

        try
        {
            logger.LogInformationEvent("greenhouse_extractor", "executing_js_extraction");

            var jsonResult = await page.EvaluateAsync<string>(
            $@"(() => {{
                // Greenhouse uses .field-wrapper for each field
                const form = document.querySelector('#application-form, #application_form, form');
                if (!form) {{
                    console.log('[GREENHOUSE-EXTRACTOR] Form not found');
                    return '[]';
                }}

                const fields = form.querySelectorAll('.field-wrapper');
                const results = [];
                console.log('[GREENHOUSE-EXTRACTOR] Found .field-wrapper count:', fields.length);

                let fieldIndex = 0;
                for (let i = 0; i < fields.length; i++) {{
                    const field = fields[i];

                    // Skip file inputs (resume/cover letter uploads)
                    if (field.querySelector('.file-upload') || field.querySelector(""input[type='file']"")) {{
                        console.log('[GREENHOUSE-EXTRACTOR] Skipping field', i, '- file upload');
                        continue;
                    }}

                    // Skip phone input (complex component)
                    if (field.querySelector('.phone-input') || field.querySelector('fieldset.phone-input')) {{
                        console.log('[GREENHOUSE-EXTRACTOR] Skipping field', i, '- phone input');
                        continue;
                    }}

                    // Get label text - look for label element
                    const labelEl = field.querySelector('label');
                    let labelText = '';

                    if (labelEl) {{
                        // Clone to remove child elements (like the asterisk span)
                        const clone = labelEl.cloneNode(true);
                        // Remove the required asterisk span
                        const asteriskSpan = clone.querySelector('span[aria-hidden]');
                        if (asteriskSpan) asteriskSpan.remove();
                        labelText = clone.innerText?.trim() || '';
                    }}

                    console.log('[GREENHOUSE-EXTRACTOR] Field', i, 'label:', labelText);

                    if (!labelText) {{
                        console.log('[GREENHOUSE-EXTRACTOR] Skipping field', i, '- no label text');
                        continue;
                    }}

                    // Check if required - check aria-required on input or asterisk in label
                    const hasAriaRequired = field.querySelector('[aria-required=""true""]') != null;
                    const hasAsterisk = labelEl?.querySelector('span[aria-hidden=""true""]')?.textContent?.includes('*') || false;
                    const isRequired = hasAriaRequired || hasAsterisk;

                    // Detect field type and extract options
                    let fieldType = 'Text';
                    let options = [];
                    let inputId = '';

                    // Check for react-select (used for dropdowns in Greenhouse)
                    if (field.querySelector('.select-shell') || field.querySelector('.select__control')) {{
                        fieldType = 'Select';
                        // React-select options are loaded dynamically, we can't extract them from DOM
                        // But we can get the input id
                        const selectInput = field.querySelector('input[role=""combobox""]');
                        if (selectInput) inputId = selectInput.id;
                    }}
                    // Check for native select
                    else if (field.querySelector('select')) {{
                        fieldType = 'Select';
                        const selectEl = field.querySelector('select');
                        inputId = selectEl?.id || '';
                        const selectOptions = field.querySelectorAll('select option');
                        options = Array.from(selectOptions)
                            .map(o => o.innerText?.trim() || '')
                            .filter(t => t.length > 0 && t !== 'Select...' && t !== '--' && t !== 'Select');
                    }}
                    // Check for textarea
                    else if (field.querySelector('textarea')) {{
                        fieldType = 'TextArea';
                        const textareaEl = field.querySelector('textarea');
                        inputId = textareaEl?.id || '';
                    }}
                    // Check for radio buttons
                    else if (field.querySelector(""input[type='radio']"")) {{
                        fieldType = 'Radio';
                        const radios = field.querySelectorAll(""input[type='radio']"");
                        for (const radio of radios) {{
                            const label = document.querySelector(""label[for='"" + radio.id + ""']"");
                            const text = label?.innerText?.trim() || radio.value || '';
                            if (text) options.push(text);
                        }}
                        if (radios.length > 0) inputId = radios[0].id;
                    }}
                    // Check for checkboxes
                    else if (field.querySelectorAll(""input[type='checkbox']"").length > 0) {{
                        fieldType = 'Checkbox';
                        const checkboxes = field.querySelectorAll(""input[type='checkbox']"");
                        if (checkboxes.length > 1) {{
                            for (const cb of checkboxes) {{
                                const label = document.querySelector(""label[for='"" + cb.id + ""']"");
                                const text = label?.innerText?.trim() || cb.value || '';
                                if (text) options.push(text);
                            }}
                        }}
                        if (checkboxes.length > 0) inputId = checkboxes[0].id;
                    }}
                    // Default to text input
                    else {{
                        const textInput = field.querySelector('input.input__single-line, input[type=""text""], input[type=""email""], input[type=""url""], input[type=""number""]');
                        if (textInput) {{
                            inputId = textInput.id;
                        }}
                    }}

                    console.log('[GREENHOUSE-EXTRACTOR] Field', i, 'type:', fieldType, 'inputId:', inputId, 'options:', options.length);

                    results.push({{
                        Index: fieldIndex,
                        LabelText: labelText,
                        IsRequired: isRequired,
                        FieldType: fieldType,
                        Options: options.length > 0 ? options : null,
                        InputId: inputId
                    }});
                    fieldIndex++;
                }}

                console.log('[GREENHOUSE-EXTRACTOR] Total extracted:', results.length);
                return JSON.stringify(results);
            }})()", cancellationToken);

            logger.LogInformationEvent("greenhouse_extractor", "js_extraction_raw_result",
                ("JsonLength", jsonResult?.Length ?? 0),
                ("JsonPreview", jsonResult?.Length > 200 ? jsonResult[..200] + "..." : jsonResult ?? "null"));

            if (string.IsNullOrEmpty(jsonResult) || jsonResult == "[]")
            {
                var totalFields = await page.CountAsync(GreenhouseFormSelectors.FieldEntry, cancellationToken);
                logger.LogWarningEvent("greenhouse_extractor", "no_fields_extracted",
                    ("TotalFieldsFound", totalFields),
                    ("JsonResult", jsonResult ?? "null"));
                return questions;
            }

            var extractedData = JsonSerializer.Deserialize<List<ExtractedFieldData>>(jsonResult, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            logger.LogInformationEvent("greenhouse_extractor", "js_extraction_result",
                ("FieldsExtracted", extractedData?.Count ?? 0));

            if (extractedData == null || extractedData.Count == 0)
            {
                logger.LogWarningEvent("greenhouse_extractor", "deserialization_returned_empty");
                return questions;
            }

            foreach (var data in extractedData)
            {
                var fieldType = data.FieldType switch
                {
                    "TextArea" => FormFieldType.TextArea,
                    "Select" => FormFieldType.Select,
                    "Radio" => FormFieldType.Radio,
                    "Checkbox" => FormFieldType.Checkbox,
                    _ => FormFieldType.Text
                };

                string? optionsJson = null;
                if (data.Options != null && data.Options.Count > 0)
                {
                    optionsJson = JsonSerializer.Serialize(data.Options);
                }

                var question = new FormQuestion
                {
                    QuestionText = data.LabelText,
                    FieldType = fieldType,
                    IsRequired = data.IsRequired,
                    Options = optionsJson,
                    Status = FormQuestionStatus.Pending
                };
                question.QuestionHash = FormQuestion.ComputeQuestionHash(question.QuestionText);

                questions.Add(new ExtractedGreenhouseQuestion(question, data.Index, data.InputId));

                logger.LogInformationEvent("greenhouse_extractor", "question_extracted",
                    ("Label", data.LabelText),
                    ("FieldType", fieldType.ToString()),
                    ("IsRequired", data.IsRequired),
                    ("FieldIndex", data.Index),
                    ("InputId", data.InputId ?? "N/A"),
                    ("HasOptions", optionsJson != null),
                    ("OptionsCount", data.Options?.Count ?? 0));
            }

            logger.LogInformationEvent("greenhouse_extractor", ">>> EXTRACT_COMPLETE <<<",
                ("TotalQuestions", questions.Count));

            return questions;
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, "greenhouse_extractor", ">>> EXTRACT_EXCEPTION <<<",
                ("ExceptionType", ex.GetType().Name),
                ("Message", ex.Message),
                ("StackTrace", ex.StackTrace ?? "N/A"));
            return questions;
        }
    }

    private class ExtractedFieldData
    {
        public int Index { get; set; }
        public string LabelText { get; set; } = string.Empty;
        public bool IsRequired { get; set; }
        public string FieldType { get; set; } = "Text";
        public List<string>? Options { get; set; }
        public string? InputId { get; set; }
    }
}
