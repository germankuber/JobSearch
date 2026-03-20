using JobSearch.Infrastructure.Logging;
using JobSearch.Infrastructure.Browser;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin;

public class LinkedinFormFiller(IStructuredLogger<LinkedinFormFiller> logger)
{
    public async Task FillFormAnswersAsync(
        BrowserPage page,
        List<FormQuestion> questions,
        Dictionary<string, string> answers,
        CancellationToken cancellationToken)
    {
        for (var i = 0; i < questions.Count; i++)
        {
            var question = questions[i];
            var questionPreview = question.QuestionText[..Math.Min(50, question.QuestionText.Length)];

            if (!answers.TryGetValue(question.QuestionHash, out var answer))
            {
                logger.LogInformationEvent("linkedin", "skipping_question_no_answer",
                    ("Index", i),
                    ("Question", questionPreview),
                    ("FieldType", question.FieldType.ToString()));
                continue;
            }

            logger.LogInformationEvent("linkedin", "filling_field",
                ("Index", i),
                ("Question", questionPreview),
                ("FieldType", question.FieldType.ToString()),
                ("Answer", answer[..Math.Min(30, answer.Length)]));

            try
            {
                await FillFieldAsync(page, i, question, answer, cancellationToken);
                await page.WaitAsync(300, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarningEvent("linkedin", "error_filling_field",
                    ("Index", i),
                    ("Question", questionPreview),
                    ("FieldType", question.FieldType.ToString()),
                    ("Error", ex.Message));
            }
        }
    }

    private async Task FillFieldAsync(
        BrowserPage page,
        int formElementIndex,
        FormQuestion question,
        string answer,
        CancellationToken cancellationToken)
    {
        var questionPreview = question.QuestionText[..Math.Min(50, question.QuestionText.Length)];

        switch (question.FieldType)
        {
            case FormFieldType.Select:
                // Get available options and find the best match
                var options = await page.GetAllTextContentsNthAsync(
                    LinkedinSelectors.FormElement, formElementIndex,
                    $"{LinkedinSelectors.FormSelect} option", cancellationToken);

                var matchedOption = FindMatchingOption(options, answer);
                if (matchedOption != null)
                {
                    await page.SelectOptionInsideNthAsync(
                        LinkedinSelectors.FormElement, formElementIndex,
                        LinkedinSelectors.FormSelect, matchedOption, cancellationToken);
                    logger.LogInformationEvent("linkedin", "filled_select",
                        ("Question", questionPreview),
                        ("Answer", answer),
                        ("MatchedOption", matchedOption));
                }
                else
                {
                    logger.LogWarningEvent("linkedin", "no_matching_option",
                        ("Question", questionPreview),
                        ("Answer", answer),
                        ("AvailableOptions", string.Join(", ", options.Take(5))));
                }
                break;

            case FormFieldType.Text:
                // Find the text input INSIDE the Nth form element
                await page.FillInsideNthAsync(
                    LinkedinSelectors.FormElement, formElementIndex,
                    LinkedinSelectors.FormTextInput, answer, cancellationToken);
                logger.LogInformationEvent("linkedin", "filled_text",
                    ("Question", questionPreview),
                    ("Answer", answer));
                break;

            case FormFieldType.TextArea:
                // Find the textarea INSIDE the Nth form element
                await page.FillInsideNthAsync(
                    LinkedinSelectors.FormElement, formElementIndex,
                    LinkedinSelectors.FormTextArea, answer, cancellationToken);
                logger.LogInformationEvent("linkedin", "filled_textarea",
                    ("Question", questionPreview),
                    ("Answer", answer[..Math.Min(30, answer.Length)]));
                break;

            case FormFieldType.Radio:
                await FillRadioOrCheckboxAsync(page, formElementIndex, answer, "filled_radio", questionPreview, cancellationToken);
                break;

            case FormFieldType.Checkbox:
                await FillRadioOrCheckboxAsync(page, formElementIndex, answer, "filled_checkbox", questionPreview, cancellationToken);
                break;
        }
    }

    private async Task FillRadioOrCheckboxAsync(
        BrowserPage page,
        int formElementIndex,
        string answer,
        string logEvent,
        string questionPreview,
        CancellationToken cancellationToken)
    {
        // Get all labels inside this specific form element
        var labels = await page.GetAllInnerTextsNthAsync(
            LinkedinSelectors.FormElement, formElementIndex, "label", cancellationToken);

        // Find which label matches the answer
        for (var labelIndex = 0; labelIndex < labels.Count; labelIndex++)
        {
            if (labels[labelIndex].Trim().Equals(answer, StringComparison.OrdinalIgnoreCase))
            {
                // Click the label by text content - Playwright supports :has-text selector
                var labelSelector = $"label:has-text(\"{answer}\")";
                await page.ClickInsideNthAsync(LinkedinSelectors.FormElement, formElementIndex, labelSelector, cancellationToken);
                logger.LogInformationEvent("linkedin", logEvent,
                    ("Question", questionPreview),
                    ("Answer", answer));
                return;
            }
        }
    }

    private static string? FindMatchingOption(List<string> options, string answer)
    {
        var trimmedAnswer = answer.Trim();

        // 1. Exact match
        var exactMatch = options.FirstOrDefault(o =>
            o.Trim().Equals(trimmedAnswer, StringComparison.OrdinalIgnoreCase));
        if (exactMatch != null) return exactMatch.Trim();

        // 2. Option contains the answer
        var containsMatch = options.FirstOrDefault(o =>
            o.Trim().Contains(trimmedAnswer, StringComparison.OrdinalIgnoreCase));
        if (containsMatch != null) return containsMatch.Trim();

        // 3. Answer contains the option
        var reverseMatch = options.FirstOrDefault(o =>
            trimmedAnswer.Contains(o.Trim(), StringComparison.OrdinalIgnoreCase));
        if (reverseMatch != null) return reverseMatch.Trim();

        return null;
    }
}
