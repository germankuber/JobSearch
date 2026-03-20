namespace JobSearch.Api.Features.JobAlerts.TestFiltering;

public record TestJobAlertFilteringResponse(
    string JobPostingPreview,
    int Threshold,
    int Score,
    bool Passed,
    string? Reasoning);
