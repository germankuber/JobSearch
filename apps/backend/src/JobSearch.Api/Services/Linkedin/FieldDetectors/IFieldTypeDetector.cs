using JobSearch.Infrastructure.Browser;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin.FieldDetectors;

public interface IFieldTypeDetector
{
    FormFieldType FieldType { get; }
    string Selector { get; }
    Task<bool> CanHandleAsync(BrowserPage page, int formElementIndex, CancellationToken cancellationToken);
    Task<List<string>> ExtractOptionsAsync(BrowserPage page, int formElementIndex, CancellationToken cancellationToken);
}
