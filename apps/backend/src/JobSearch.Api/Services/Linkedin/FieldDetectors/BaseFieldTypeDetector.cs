using JobSearch.Infrastructure.Browser;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin.FieldDetectors;

public abstract class BaseFieldTypeDetector : IFieldTypeDetector
{
    public abstract FormFieldType FieldType { get; }
    public abstract string Selector { get; }

    public async Task<bool> CanHandleAsync(BrowserPage page, int formElementIndex, CancellationToken cancellationToken)
    {
        var count = await page.CountNthAsync(LinkedinSelectors.FormElement, formElementIndex, Selector, cancellationToken);
        return count > 0;
    }

    public virtual Task<List<string>> ExtractOptionsAsync(BrowserPage page, int formElementIndex, CancellationToken cancellationToken) =>
        Task.FromResult(new List<string>());
}
