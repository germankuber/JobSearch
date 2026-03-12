using JobSearch.Api.Services.Storage;

namespace JobSearch.Api.Features.Resume.Get;

public static class Endpoint
{
    private const string ResumeContainerName = "resumes";
    private static readonly string[] PossibleExtensions = [".pdf", ".doc", ".docx", ".odt", ".rtf"];

    public static void MapGetResumeEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/resume", async (IBlobStorageService blobStorage, CancellationToken cancellationToken) =>
        {
            foreach (var ext in PossibleExtensions)
            {
                var blobName = $"current-resume{ext}";
                if (await blobStorage.ExistsAsync(ResumeContainerName, blobName, cancellationToken))
                {
                    var contentType = ext switch
                    {
                        ".pdf" => "application/pdf",
                        ".doc" => "application/msword",
                        ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                        ".odt" => "application/vnd.oasis.opendocument.text",
                        ".rtf" => "application/rtf",
                        _ => "application/octet-stream"
                    };

                    return Results.Ok(new GetResumeResponse(true, blobName, contentType));
                }
            }

            return Results.Ok(new GetResumeResponse(false, null, null));
        })
        .WithName(nameof(ResumeEndpointNames.GetResume))
        .WithTags(nameof(ResumeTags.Resume))
        .Produces<GetResumeResponse>(StatusCodes.Status200OK);
}

public record GetResumeResponse(
    bool HasResume,
    string? BlobName,
    string? ContentType);
