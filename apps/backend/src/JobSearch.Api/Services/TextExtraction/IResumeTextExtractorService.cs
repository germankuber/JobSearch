namespace JobSearch.Api.Services.TextExtraction;

public interface IResumeTextExtractorService
{
    Task<string> ExtractTextAsync(Stream fileStream, string contentType, CancellationToken cancellationToken = default);
}
