using JobSearch.Api.Services.Storage;

namespace JobSearch.Api.Features.Resume.Upload;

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

    public static void MapUploadResumeEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/resume", async (IFormFile file, IBlobStorageService blobStorage, CancellationToken cancellationToken) =>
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

            await using var stream = file.OpenReadStream();
            var url = await blobStorage.UploadAsync(ResumeContainerName, blobName, stream, contentType, cancellationToken);

            return Results.Ok(new UploadResumeResponse(blobName, file.FileName, contentType, file.Length, DateTime.UtcNow));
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
    DateTime UploadedAt);
