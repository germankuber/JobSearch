using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using UglyToad.PdfPig;

namespace JobSearch.Api.Services.TextExtraction;

public class ResumeTextExtractorService(ILogger<ResumeTextExtractorService> logger) : IResumeTextExtractorService
{
    public async Task<string> ExtractTextAsync(Stream fileStream, string contentType, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Extracting text from file with content type: {ContentType}", contentType);

        return contentType switch
        {
            "application/pdf" => await ExtractFromPdfAsync(fileStream, cancellationToken),
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document" => await ExtractFromDocxAsync(fileStream, cancellationToken),
            "application/msword" => throw new NotSupportedException("Legacy .doc format is not supported. Please convert to .docx or .pdf"),
            _ => throw new NotSupportedException($"Content type {contentType} is not supported for text extraction")
        };
    }

    private Task<string> ExtractFromPdfAsync(Stream fileStream, CancellationToken cancellationToken)
    {
        return Task.Run(() =>
        {
            var textBuilder = new StringBuilder();

            using var document = PdfDocument.Open(fileStream);

            foreach (var page in document.GetPages())
            {
                cancellationToken.ThrowIfCancellationRequested();
                textBuilder.AppendLine(page.Text);
            }

            var extractedText = textBuilder.ToString().Trim();
            logger.LogInformation("Extracted {CharCount} characters from PDF", extractedText.Length);

            return extractedText;
        }, cancellationToken);
    }

    private Task<string> ExtractFromDocxAsync(Stream fileStream, CancellationToken cancellationToken)
    {
        return Task.Run(() =>
        {
            var textBuilder = new StringBuilder();

            using var document = WordprocessingDocument.Open(fileStream, false);
            var body = document.MainDocumentPart?.Document?.Body;

            if (body is null)
            {
                logger.LogWarning("DOCX document has no body content");
                return string.Empty;
            }

            foreach (var paragraph in body.Descendants<Paragraph>())
            {
                cancellationToken.ThrowIfCancellationRequested();
                textBuilder.AppendLine(paragraph.InnerText);
            }

            var extractedText = textBuilder.ToString().Trim();
            logger.LogInformation("Extracted {CharCount} characters from DOCX", extractedText.Length);

            return extractedText;
        }, cancellationToken);
    }
}
