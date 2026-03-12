using JobSearch.Data.Models;

namespace JobSearch.Api.Features.Processes.GetByConfiguration;

public record GetProcessesByConfigurationResponse(
    Guid ConfigurationId,
    string ConfigurationName,
    ProviderType ProviderType,
    List<ProcessSummaryDto> Processes,
    ProcessesPaginationInfo Pagination,
    int PendingApprovedCount = 0);

public record ProcessSummaryDto(
    Guid Id,
    DateTime StartedAt,
    DateTime? FinishedAt,
    ProcessStatus Status,
    int TotalApplications,
    int AppliedCount,
    int NeedsAnswersCount,
    int AlreadyAppliedCount,
    int ErrorCount,
    int PendingQuestionsCount);

public record ProcessesPaginationInfo(
    int PageNumber,
    int PageSize,
    int TotalCount,
    int TotalPages);
