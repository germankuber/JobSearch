using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.AI;
using JobSearch.Api.Services.Documents;
using JobSearch.Api.Services.JobDescription;
using JobSearch.Api.Services.TextExtraction;
using Microsoft.AspNetCore.Mvc;

namespace JobSearch.Api.Features.ResumeAnalysis.Tailor;

public class TailorResumeLogger;

public static class Endpoint
{
    private const long MaxFileSizeBytes = 10 * 1024 * 1024;
    private const int MaxJobDescriptionLength = 20_000;

    private static readonly string[] AllowedExtensions = [".pdf", ".docx"];
    private static readonly string[] AllowedContentTypes =
    [
        "application/pdf",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
    ];

    public static void MapTailorResumeEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/resume-analysis/tailor", async (
            [FromForm] IFormFile file,
            [FromForm] string? jobDescription,
            [FromForm] string? jobUrl,
            [FromForm] string? company,
            IResumeTextExtractorService textExtractor,
            IJobDescriptionFetcher jobDescriptionFetcher,
            IResumeTailoringService tailoringService,
            IMarkdownToDocxConverter docxConverter,
            IStructuredLogger<TailorResumeLogger> logger,
            CancellationToken cancellationToken) =>
        {
            if (file is null || file.Length == 0)
                return Results.BadRequest(new { Message = "Resume file is required." });

            if (file.Length > MaxFileSizeBytes)
                return Results.BadRequest(new { Message = $"File exceeds the maximum size of {MaxFileSizeBytes / (1024 * 1024)} MB." });

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                return Results.BadRequest(new { Message = $"Invalid file type. Allowed: {string.Join(", ", AllowedExtensions)}" });

            var contentType = AllowedContentTypes.Contains(file.ContentType)
                ? file.ContentType
                : extension switch
                {
                    ".pdf" => "application/pdf",
                    ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                    _ => file.ContentType
                };

            if (!AllowedContentTypes.Contains(contentType))
                return Results.BadRequest(new { Message = "Unsupported content type for tailoring." });

            var hasUrl = !string.IsNullOrWhiteSpace(jobUrl);
            var hasDescription = !string.IsNullOrWhiteSpace(jobDescription);

            if (!hasUrl && !hasDescription)
                return Results.BadRequest(new { Message = "Provide either a job URL or a job description." });

            string finalJobDescription;
            if (hasUrl)
            {
                if (!Uri.TryCreate(jobUrl, UriKind.Absolute, out var uri) ||
                    (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                {
                    return Results.BadRequest(new { Message = "Invalid job URL. Must be an absolute http(s) URL." });
                }

                try
                {
                    var fetched = await jobDescriptionFetcher.FetchAsync(uri, cancellationToken);
                    if (string.IsNullOrWhiteSpace(fetched.Markdown))
                        return Results.BadRequest(new { Message = "Could not extract job description from the URL." });

                    finalJobDescription = fetched.Markdown;
                }
                catch (InvalidOperationException ex)
                {
                    logger.LogWarningEvent("ResumeTailoring", "JobUrlFetchFailed",
                        ("Url", jobUrl!),
                        ("Error", ex.Message));
                    return Results.BadRequest(new { Message = $"Failed to fetch job description: {ex.Message}" });
                }
            }
            else
            {
                finalJobDescription = jobDescription!;
            }

            if (finalJobDescription.Length > MaxJobDescriptionLength)
                finalJobDescription = finalJobDescription[..MaxJobDescriptionLength];

            string resumeText;
            try
            {
                await using var stream = file.OpenReadStream();
                resumeText = await textExtractor.ExtractTextAsync(stream, contentType, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarningEvent("ResumeTailoring", "TextExtractionFailed", ("Error", ex.Message));
                return Results.BadRequest(new { Message = "Failed to extract text from the resume file." });
            }

            if (string.IsNullOrWhiteSpace(resumeText))
                return Results.BadRequest(new { Message = "Could not extract any text from the resume file." });

            try
            {
                var tailored = await tailoringService.TailorAsync(resumeText, finalJobDescription, company, cancellationToken);

                if (string.IsNullOrWhiteSpace(tailored.Markdown))
                    return Results.Problem(
                        title: "Empty tailoring response",
                        detail: "The AI service did not return a tailored CV.",
                        statusCode: StatusCodes.Status500InternalServerError);

                var docxBytes = docxConverter.Convert(tailored.Markdown);

                var safeCompany = SanitizeFilename(company);
                var datePart = DateTime.UtcNow.ToString("yyyyMMdd");
                var filename = string.IsNullOrEmpty(safeCompany)
                    ? $"cv-tailored-{datePart}.docx"
                    : $"cv-tailored-{safeCompany}-{datePart}.docx";

                logger.LogInformationEvent("ResumeTailoring", "Tailor_FileGenerated",
                    ("Filename", filename),
                    ("Bytes", docxBytes.Length));

                return Results.File(
                    fileContents: docxBytes,
                    contentType: "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                    fileDownloadName: filename);
            }
            catch (InvalidOperationException ex)
            {
                logger.LogWarningEvent("ResumeTailoring", "Tailor_ConfigurationMissing", ("Error", ex.Message));
                return Results.Problem(
                    title: "AI provider not configured",
                    detail: ex.Message,
                    statusCode: StatusCodes.Status400BadRequest);
            }
            catch (Exception ex)
            {
                logger.LogErrorEvent(ex, "ResumeTailoring", "Tailor_Failed",
                    ("ResumeChars", resumeText.Length),
                    ("JobDescriptionChars", finalJobDescription.Length),
                    ("ExceptionType", ex.GetType().FullName ?? "unknown"),
                    ("ExceptionMessage", ex.Message),
                    ("InnerType", ex.InnerException?.GetType().FullName ?? string.Empty),
                    ("InnerMessage", ex.InnerException?.Message ?? string.Empty));
                return Results.Problem(
                    title: "Resume tailoring failed",
                    detail: $"The AI service could not tailor the resume: {ex.Message}",
                    statusCode: StatusCodes.Status500InternalServerError);
            }
        })
        .WithName(nameof(ResumeAnalysisEndpointNames.TailorResume))
        .WithTags(nameof(ResumeAnalysisTags.ResumeAnalysis))
        .Accepts<TailorResumeRequest>("multipart/form-data")
        .Produces(StatusCodes.Status200OK, contentType: "application/vnd.openxmlformats-officedocument.wordprocessingml.document")
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status500InternalServerError)
        .DisableAntiforgery();

    private static string SanitizeFilename(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(input.Trim()
            .Where(c => !invalid.Contains(c) && c != ' ')
            .Select(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '-')
            .ToArray())
            .Trim('-');

        return string.IsNullOrEmpty(cleaned) ? string.Empty : cleaned.ToLowerInvariant();
    }
}

public record TailorResumeRequest(IFormFile File, string? JobDescription, string? JobUrl, string? Company);
