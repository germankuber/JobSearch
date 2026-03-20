using System.Text.Json;
using JobSearch.Infrastructure.Logging;
using JobSearch.Infrastructure.Browser;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Executors.ExternalJobSites;

public record ExtractedFormQuestion(FormQuestion Question, int FieldIndex);

public static class AshbyFormSelectors
{
    // Field entries can be divs or fieldsets - use multiple selectors to catch all variants
    public const string FieldEntry = ".ashby-application-form-field-entry, ._fieldEntry_17tft_29";
    public const string FieldLabel = "label.ashby-application-form-question-title, label._label_17tft_43";
    public const string RequiredIndicator = "._required_101oc_92";
    public const string TextInput = "input[type='text'], input[type='email'], input[type='tel'], input[type='url']";
    public const string TextArea = "textarea";
    public const string FileInput = "input[type='file']";
    public const string SelectInput = "select";
    public const string RadioInput = "input[type='radio']";
    public const string CheckboxInput = "input[type='checkbox']:not(._input_y2cw4_79)"; // Exclude hidden yes/no checkboxes
    public const string YesNoButtons = "._yesno_17tft_149"; // Yes/No button container
    public const string YesNoOption = "._option_y2cw4_33"; // Individual Yes/No button
    public const string RadioLabel = "label";
    public const string FormContainer = "div.ashby-application-form-container";
}

public class AshbyFormExtractor(IStructuredLogger<AshbyFormExtractor> logger)
{
    public async Task<List<ExtractedFormQuestion>> ExtractFormQuestionsAsync(BrowserPage page, CancellationToken cancellationToken)
    {
        logger.LogInformationEvent("ashby_extractor", ">>> EXTRACT_START <<<");

        var questions = new List<ExtractedFormQuestion>();

        try
        {
            // First log the selectors we're using
            logger.LogInformationEvent("ashby_extractor", "selectors",
                ("FieldEntry", AshbyFormSelectors.FieldEntry),
                ("FieldLabel", AshbyFormSelectors.FieldLabel));

            // Use JavaScript to extract all form data at once - returns JSON string to avoid Playwright deserialization issues
            logger.LogInformationEvent("ashby_extractor", "executing_js_extraction");

            var jsonResult = await page.EvaluateAsync<string>(
            $@"(() => {{
                const fieldSelector = ""{AshbyFormSelectors.FieldEntry}"";
                const labelSelector = ""{AshbyFormSelectors.FieldLabel}"";
                const fields = document.querySelectorAll(fieldSelector);
                const results = [];

                console.log('[ASHBY-EXTRACTOR] Found fields:', fields.length);

                for (let i = 0; i < fields.length; i++) {{
                    const field = fields[i];

                    // Skip file inputs (resume upload)
                    if (field.querySelector(""input[type='file']"")) {{
                        console.log('[ASHBY-EXTRACTOR] Skipping field', i, '- has file input');
                        continue;
                    }}

                    // Get label text
                    const labelEl = field.querySelector(labelSelector);
                    const labelText = labelEl?.innerText?.trim() || '';

                    console.log('[ASHBY-EXTRACTOR] Field', i, 'label:', labelText);

                    if (!labelText) {{
                        console.log('[ASHBY-EXTRACTOR] Skipping field', i, '- no label text');
                        continue;
                    }}

                    // Check if required
                    const labelClass = labelEl?.className || '';
                    const isRequired = labelClass.includes('_required_');

                    // Detect field type and extract options
                    let fieldType = 'Text';
                    let options = [];

                    // Check for Autocomplete/Combobox first
                    const comboboxInput = field.querySelector(""input[role=combobox], input[aria-autocomplete=list]"");
                    if (comboboxInput) {{
                        fieldType = ""Autocomplete"";
                        // Try to get options from the associated listbox
                        const ariaControls = comboboxInput.getAttribute(""aria-controls"");
                        if (ariaControls) {{
                            const listbox = document.getElementById(ariaControls);
                            if (listbox) {{
                                const optionEls = listbox.querySelectorAll(""[role=option] span"");
                                options = Array.from(optionEls).map(o => o.innerText?.trim() || '').filter(t => t.length > 0);
                            }}
                        }}
                    }}
                    // Check for Yes/No buttons (they're buttons, not inputs)
                    else if (field.querySelector(""._yesno_17tft_149"")) {{
                        fieldType = 'Radio';
                        const yesNoButtons = field.querySelectorAll(""._option_y2cw4_33"");
                        options = Array.from(yesNoButtons).map(b => b.innerText?.trim() || '').filter(t => t.length > 0);
                    }}
                    // Check for textarea
                    else if (field.querySelector(""textarea"")) {{
                        fieldType = 'TextArea';
                    }}
                    // Check for select
                    else if (field.querySelector(""select"")) {{
                        fieldType = 'Select';
                        const selectOptions = field.querySelectorAll(""select option"");
                        options = Array.from(selectOptions).map(o => o.innerText?.trim() || '').filter(t => t.length > 0);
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
                    }}
                    // Check for checkboxes (but not hidden yes/no ones)
                    else if (field.querySelector(""input[type='checkbox']:not(._input_y2cw4_79)"")) {{
                        fieldType = 'Checkbox';
                        const checkboxes = field.querySelectorAll(""input[type='checkbox']:not(._input_y2cw4_79)"");
                        if (checkboxes.length > 1) {{
                            for (const cb of checkboxes) {{
                                const label = document.querySelector(""label[for='"" + cb.id + ""']"");
                                const text = label?.innerText?.trim() || cb.value || '';
                                if (text) options.push(text);
                            }}
                        }}
                    }}

                    console.log('[ASHBY-EXTRACTOR] Field', i, 'type:', fieldType, 'options:', options.length);

                    results.push({{
                        Index: i,
                        LabelText: labelText,
                        IsRequired: isRequired,
                        FieldType: fieldType,
                        Options: options.length > 0 ? options : null
                    }});
                }}

                console.log('[ASHBY-EXTRACTOR] Total extracted:', results.length);
                return JSON.stringify(results);
            }})()", cancellationToken);

        logger.LogInformationEvent("ashby_extractor", "js_extraction_raw_result",
            ("JsonLength", jsonResult?.Length ?? 0),
            ("JsonPreview", jsonResult?.Length > 200 ? jsonResult[..200] + "..." : jsonResult ?? "null"));

        if (string.IsNullOrEmpty(jsonResult) || jsonResult == "[]")
        {
            // Debug: get total field count
            var totalFields = await page.CountAsync(AshbyFormSelectors.FieldEntry, cancellationToken);
            logger.LogWarningEvent("ashby_extractor", "no_fields_extracted",
                ("TotalFieldsFound", totalFields),
                ("JsonResult", jsonResult ?? "null"));
            return questions;
        }

        // Deserialize manually
        var extractedData = JsonSerializer.Deserialize<List<ExtractedFieldData>>(jsonResult, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        logger.LogInformationEvent("ashby_extractor", "js_extraction_result",
            ("FieldsExtracted", extractedData?.Count ?? 0));

        if (extractedData == null || extractedData.Count == 0)
        {
            logger.LogWarningEvent("ashby_extractor", "deserialization_returned_empty");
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
                "Autocomplete" => FormFieldType.Autocomplete,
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

            questions.Add(new ExtractedFormQuestion(question, data.Index));

            logger.LogInformationEvent("ashby_extractor", "question_extracted",
                ("Label", data.LabelText),
                ("FieldType", fieldType.ToString()),
                ("IsRequired", data.IsRequired),
                ("FieldIndex", data.Index),
                ("HasOptions", optionsJson != null),
                ("OptionsCount", data.Options?.Count ?? 0));
        }

        logger.LogInformationEvent("ashby_extractor", ">>> EXTRACT_COMPLETE <<<",
            ("TotalQuestions", questions.Count));

        return questions;
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, "ashby_extractor", ">>> EXTRACT_EXCEPTION <<<",
                ("ExceptionType", ex.GetType().Name),
                ("Message", ex.Message),
                ("StackTrace", ex.StackTrace ?? "N/A"));
            return questions;
        }
    }

    // Helper class for JavaScript extraction result
    private class ExtractedFieldData
    {
        public int Index { get; set; }
        public string LabelText { get; set; } = string.Empty;
        public bool IsRequired { get; set; }
        public string FieldType { get; set; } = "Text";
        public List<string>? Options { get; set; }
    }
}
