namespace JobSearch.Api.Services.AI;

public interface IAiCompletionService
{
    string ProviderName { get; }
    string ModelName { get; }

    Task<string> CompleteAsync(
        string prompt,
        CancellationToken cancellationToken = default);
}
