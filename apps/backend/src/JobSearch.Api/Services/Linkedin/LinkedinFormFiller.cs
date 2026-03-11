using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.Browser;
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
            if (!answers.TryGetValue(question.QuestionHash, out var answer))
                continue;

            try
            {
                await FillFieldAsync(page, i, question, answer, cancellationToken);
                await page.WaitAsync(300, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarningEvent("linkedin", "error_filling_field",
                    ("Question", question.QuestionText[..Math.Min(50, question.QuestionText.Length)]),
                    ("FieldType", question.FieldType.ToString()),
                    ("Error", ex.Message));
            }
        }
    }

    private async Task FillFieldAsync(
        BrowserPage page,
        int index,
        FormQuestion question,
        string answer,
        CancellationToken cancellationToken)
    {
        var questionPreview = question.QuestionText[..Math.Min(50, question.QuestionText.Length)];

        switch (question.FieldType)
        {
            case FormFieldType.Select:
                await page.SelectOptionNthAsync(
                    $"{LinkedinSelectors.FormElement} {LinkedinSelectors.FormSelect}",
                    index, answer, cancellationToken);
                logger.LogInformationEvent("linkedin", "filled_select",
                    ("Question", questionPreview),
                    ("Answer", answer));
                break;

            case FormFieldType.Text:
                await page.FillNthAsync(
                    $"{LinkedinSelectors.FormElement} {LinkedinSelectors.FormTextInput}",
                    index, answer, cancellationToken);
                logger.LogInformationEvent("linkedin", "filled_text",
                    ("Question", questionPreview),
                    ("Answer", answer));
                break;

            case FormFieldType.TextArea:
                await page.FillNthAsync(
                    $"{LinkedinSelectors.FormElement} {LinkedinSelectors.FormTextArea}",
                    index, answer, cancellationToken);
                logger.LogInformationEvent("linkedin", "filled_textarea",
                    ("Question", questionPreview),
                    ("Answer", answer[..Math.Min(30, answer.Length)]));
                break;

            case FormFieldType.Radio:
                await FillRadioOrCheckboxAsync(page, index, answer, "filled_radio", questionPreview, cancellationToken);
                break;

            case FormFieldType.Checkbox:
                await FillRadioOrCheckboxAsync(page, index, answer, "filled_checkbox", questionPreview, cancellationToken);
                break;
        }
    }

    private async Task FillRadioOrCheckboxAsync(
        BrowserPage page,
        int index,
        string answer,
        string logEvent,
        string questionPreview,
        CancellationToken cancellationToken)
    {
        var labels = await page.GetAllInnerTextsNthAsync(
            LinkedinSelectors.FormElement, index, "label", cancellationToken);
        var labelIndex = labels.FindIndex(l => l.Trim().Equals(answer, StringComparison.OrdinalIgnoreCase));

        if (labelIndex >= 0)
        {
            var absoluteIndex = GetAbsoluteLabelIndex(index, labelIndex);
            await page.ClickNthAsync($"{LinkedinSelectors.FormElement} label", absoluteIndex, cancellationToken);
            logger.LogInformationEvent("linkedin", logEvent,
                ("Question", questionPreview),
                ("Answer", answer));
        }
    }

    private static int GetAbsoluteLabelIndex(int formElementIndex, int labelIndexWithinElement) =>
        formElementIndex + labelIndexWithinElement;
}
