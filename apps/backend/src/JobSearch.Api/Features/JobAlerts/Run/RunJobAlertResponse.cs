namespace JobSearch.Api.Features.JobAlerts.Run;

public record RunJobAlertResponse(
    Guid ConfigurationId,
    int ProvidersFetched,
    int JobsFetched,
    int JobsAdded,
    int JobsEnqueued);
