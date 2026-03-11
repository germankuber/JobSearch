using JobSearch.Data.Models;

namespace JobSearch.Api.Features.Processes.GetByConfiguration;

public record GetProcessesByConfigurationResponse(
    Guid ConfigurationId,
    string ConfigurationName,
    List<ProcessSummaryDto> Processes);

public record ProcessSummaryDto(
    Guid Id,
    DateTime StartedAt,
    DateTime? FinishedAt,
    JobApplicationProcessStatus Status,
    int TotalApplications,
    int AppliedCount,
    int NeedsAnswersCount,
    int AlreadyAppliedCount,
    int ErrorCount,
    int PendingQuestionsCount);
