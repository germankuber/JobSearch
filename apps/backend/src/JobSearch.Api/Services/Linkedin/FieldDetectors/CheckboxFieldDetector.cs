using JobSearch.Infrastructure.Browser;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin.FieldDetectors;

public class CheckboxFieldDetector : BaseFieldTypeDetector
{
    public override FormFieldType FieldType => FormFieldType.Checkbox;
    public override string Selector => LinkedinSelectors.FormCheckbox;

    public override async Task<List<string>> ExtractOptionsAsync(BrowserPage page, int formElementIndex, CancellationToken cancellationToken)
    {
        var options = await page.GetAllInnerTextsNthAsync(
            LinkedinSelectors.FormElement,
            formElementIndex,
            "label",
            cancellationToken);

        return options.Where(o => !string.IsNullOrWhiteSpace(o)).ToList();
    }
}
