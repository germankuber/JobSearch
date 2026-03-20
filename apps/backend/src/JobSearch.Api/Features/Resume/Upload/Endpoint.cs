using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.Storage;
using JobSearch.Api.Services.TextExtraction;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;
using ResumeEntity = JobSearch.Data.Models.Resume;

namespace JobSearch.Api.Features.Resume.Upload;

public class ResumeUploadLogger;

public static class Endpoint
{
    private const string ResumeContainerName = "resumes";
    private const string ResumeBlobName = "current-resume";
    private static readonly string[] AllowedExtensions = [".pdf", ".doc", ".docx", ".odt", ".rtf"];
    private static readonly string[] AllowedContentTypes =
    [
        "application/pdf",
        "application/msword",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "application/vnd.oasis.opendocument.text",
        "application/rtf"
    ];
    private static readonly string[] SupportedTextExtractionTypes =
    [
        "application/pdf",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
    ];

    public static void MapUploadResumeEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/resume", async (
            IFormFile file,
            IBlobStorageService blobStorage,
            IResumeTextExtractorService textExtractor,
            ApplicationDbContext dbContext,
            IStructuredLogger<ResumeUploadLogger> logger,
            CancellationToken cancellationToken) =>
        {
            if (file.Length == 0)
                return Results.BadRequest(new { Message = "File is empty" });

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                return Results.BadRequest(new { Message = $"Invalid file type. Allowed types: {string.Join(", ", AllowedExtensions)}" });

            var contentType = file.ContentType;
            if (!AllowedContentTypes.Contains(contentType))
                contentType = "application/octet-stream";

            var blobName = $"{ResumeBlobName}{extension}";

            // Upload to blob storage
            await using var stream = file.OpenReadStream();
            await blobStorage.UploadAsync(ResumeContainerName, blobName, stream, contentType, cancellationToken);

            // Extract text if supported
            string? extractedText = null;
            if (SupportedTextExtractionTypes.Contains(contentType))
            {
                try
                {
                    // Reset stream position for text extraction
                    stream.Position = 0;
                    extractedText = await textExtractor.ExtractTextAsync(stream, contentType, cancellationToken);
                    logger.LogInformationEvent("Resume", "TextExtracted", ("CharCount", extractedText.Length));
                }
                catch (Exception ex)
                {
                    logger.LogWarningEvent("Resume", "TextExtractionFailed", ("Error", ex.Message));
                }
            }

            // Find existing resume or create new one
            var existingResume = await dbContext.Resumes.FirstOrDefaultAsync(cancellationToken);

            if (existingResume is not null)
            {
                existingResume.FileName = file.FileName;
                existingResume.BlobName = blobName;
                existingResume.ContentType = contentType;
                existingResume.FileSize = file.Length;
                existingResume.ExtractedText = extractedText;
                existingResume.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                var resume = new ResumeEntity
                {
                    Id = Guid.NewGuid(),
                    FileName = file.FileName,
                    BlobName = blobName,
                    ContentType = contentType,
                    FileSize = file.Length,
                    ExtractedText = extractedText,
                    CreatedAt = DateTime.UtcNow
                };
                dbContext.Resumes.Add(resume);
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            return Results.Ok(new UploadResumeResponse(blobName, file.FileName, contentType, file.Length, DateTime.UtcNow, extractedText is not null));
        })
        .WithName(nameof(ResumeEndpointNames.UploadResume))
        .WithTags(nameof(ResumeTags.Resume))
        .Produces<UploadResumeResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .DisableAntiforgery();
}

public record UploadResumeResponse(
    string BlobName,
    string OriginalFileName,
    string ContentType,
    long FileSize,
    DateTime UploadedAt,
    bool TextExtracted);
