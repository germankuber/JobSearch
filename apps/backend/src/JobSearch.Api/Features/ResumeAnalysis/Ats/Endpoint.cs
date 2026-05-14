using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.AI;
using JobSearch.Api.Services.JobDescription;
using JobSearch.Api.Services.TextExtraction;
using Microsoft.AspNetCore.Mvc;

namespace JobSearch.Api.Features.ResumeAnalysis.Ats;

public class AnalyzeResumeAtsLogger;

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

    public static void MapAnalyzeResumeAtsEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/resume-analysis/ats", async (
            [FromForm] IFormFile file,
            [FromForm] string? jobDescription,
            [FromForm] string? jobUrl,
            [FromForm] string? company,
            IResumeTextExtractorService textExtractor,
            IJobDescriptionFetcher jobDescriptionFetcher,
            IAtsAnalysisService atsAnalysis,
            IStructuredLogger<AnalyzeResumeAtsLogger> logger,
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
                return Results.BadRequest(new { Message = "Unsupported content type for ATS analysis." });

            var hasUrl = !string.IsNullOrWhiteSpace(jobUrl);
            var hasDescription = !string.IsNullOrWhiteSpace(jobDescription);

            if (!hasUrl && !hasDescription)
                return Results.BadRequest(new { Message = "Provide either a job URL or a job description." });

            string finalJobDescription;
            string? jobSource;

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
                    jobSource = fetched.Title is null ? uri.Host : $"{fetched.Title} ({uri.Host})";
                }
                catch (InvalidOperationException ex)
                {
                    logger.LogWarningEvent("ResumeAnalysis", "JobUrlFetchFailed",
                        ("Url", jobUrl!),
                        ("Error", ex.Message));
                    return Results.BadRequest(new { Message = $"Failed to fetch job description from URL: {ex.Message}" });
                }
            }
            else
            {
                finalJobDescription = jobDescription!;
                jobSource = "manual-text";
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
                logger.LogWarningEvent("ResumeAnalysis", "TextExtractionFailed", ("Error", ex.Message));
                return Results.BadRequest(new { Message = "Failed to extract text from the resume file." });
            }

            if (string.IsNullOrWhiteSpace(resumeText))
                return Results.BadRequest(new { Message = "Could not extract any text from the resume file." });

            logger.LogInformationEvent("ResumeAnalysis", "AtsAnalysis_Started",
                ("ResumeChars", resumeText.Length),
                ("JobDescriptionChars", finalJobDescription.Length),
                ("JobSource", jobSource),
                ("HasCompany", !string.IsNullOrWhiteSpace(company)));

            try
            {
                var result = await atsAnalysis.AnalyzeAsync(resumeText, finalJobDescription, company, cancellationToken);

                logger.LogInformationEvent("ResumeAnalysis", "AtsAnalysis_Completed",
                    ("OverallScore", result.OverallScore),
                    ("KnockoutFails", result.KnockoutFails.Count),
                    ("CriticalGaps", result.CriticalGaps.Count));

                return Results.Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                logger.LogWarningEvent("ResumeAnalysis", "AtsAnalysis_ConfigurationMissing", ("Error", ex.Message));
                return Results.Problem(
                    title: "AI provider not configured",
                    detail: ex.Message,
                    statusCode: StatusCodes.Status400BadRequest);
            }
            catch (Exception ex)
            {
                logger.LogErrorEvent(ex, "ResumeAnalysis", "AtsAnalysis_Failed",
                    ("ResumeChars", resumeText.Length),
                    ("JobDescriptionChars", finalJobDescription.Length));
                return Results.Problem(
                    title: "ATS analysis failed",
                    detail: "The AI service could not analyze the resume. Please try again.",
                    statusCode: StatusCodes.Status500InternalServerError);
            }
        })
        .WithName(nameof(ResumeAnalysisEndpointNames.AnalyzeResumeAts))
        .WithTags(nameof(ResumeAnalysisTags.ResumeAnalysis))
        .Accepts<AnalyzeResumeAtsRequest>("multipart/form-data")
        .Produces<AnalyzeResumeAtsResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status500InternalServerError)
        .DisableAntiforgery();
}

public record AnalyzeResumeAtsRequest(IFormFile File, string? JobDescription, string? JobUrl, string? Company);
