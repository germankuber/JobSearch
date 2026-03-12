using JobSearch.Api.Services.Storage;

namespace JobSearch.Api.Features.Resume.Delete;

public static class Endpoint
{
    private const string ResumeContainerName = "resumes";
    private static readonly string[] PossibleExtensions = [".pdf", ".doc", ".docx", ".odt", ".rtf"];

    public static void MapDeleteResumeEndpoint(this IEndpointRouteBuilder app) =>
        app.MapDelete("/api/resume", async (IBlobStorageService blobStorage, CancellationToken cancellationToken) =>
        {
            foreach (var ext in PossibleExtensions)
            {
                var blobName = $"current-resume{ext}";
                if (await blobStorage.ExistsAsync(ResumeContainerName, blobName, cancellationToken))
                {
                    await blobStorage.DeleteAsync(ResumeContainerName, blobName, cancellationToken);
                    return Results.Ok(new DeleteResumeResponse(true, "Resume deleted successfully"));
                }
            }

            return Results.Ok(new DeleteResumeResponse(false, "No resume found to delete"));
        })
        .WithName(nameof(ResumeEndpointNames.DeleteResume))
        .WithTags(nameof(ResumeTags.Resume))
        .Produces<DeleteResumeResponse>(StatusCodes.Status200OK);
}

public record DeleteResumeResponse(
    bool Deleted,
    string Message);
