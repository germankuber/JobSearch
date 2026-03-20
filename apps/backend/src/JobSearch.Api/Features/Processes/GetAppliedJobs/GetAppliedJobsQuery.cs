using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.Processes.GetAppliedJobs;

public record GetAppliedJobsQuery(
    Guid ProcessId,
    int PageNumber = 1,
    int PageSize = 10,
    AppliedJobStatus? Status = null,
    string? JobTitle = null,
    string? Company = null) : IRequest<IResult>;
