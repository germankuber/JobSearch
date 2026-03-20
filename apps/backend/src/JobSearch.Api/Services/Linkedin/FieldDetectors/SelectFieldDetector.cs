using JobSearch.Infrastructure.Browser;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin.FieldDetectors;

public class SelectFieldDetector : BaseFieldTypeDetector
{
    public override FormFieldType FieldType => FormFieldType.Select;
    public override string Selector => LinkedinSelectors.FormSelect;

    public override async Task<List<string>> ExtractOptionsAsync(BrowserPage page, int formElementIndex, CancellationToken cancellationToken)
    {
        var options = await page.GetAllTextContentsNthAsync(
            LinkedinSelectors.FormElement,
            formElementIndex,
            $"{LinkedinSelectors.FormSelect} {LinkedinSelectors.FormSelectOption}",
            cancellationToken);

        return options
            .Select(o => o.Trim())
            .Where(o => !string.IsNullOrWhiteSpace(o) && o != "Select an option")
            .ToList();
    }
}
