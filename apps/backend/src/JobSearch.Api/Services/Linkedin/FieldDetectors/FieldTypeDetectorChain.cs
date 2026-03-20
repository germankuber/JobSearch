using JobSearch.Infrastructure.Browser;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin.FieldDetectors;

public class FieldTypeDetectorChain(IEnumerable<IFieldTypeDetector> detectors)
{
    public async Task<FieldTypeDetectionResult> DetectAsync(
        BrowserPage page,
        int formElementIndex,
        CancellationToken cancellationToken)
    {
        foreach (var detector in detectors)
        {
            if (await detector.CanHandleAsync(page, formElementIndex, cancellationToken))
            {
                var options = await detector.ExtractOptionsAsync(page, formElementIndex, cancellationToken);
                return new FieldTypeDetectionResult(detector.FieldType, options);
            }
        }

        return new FieldTypeDetectionResult(FormFieldType.Unknown, []);
    }
}
