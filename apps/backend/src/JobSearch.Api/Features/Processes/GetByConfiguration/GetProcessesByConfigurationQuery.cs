using JobSearch.Api.Interfaces;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.Processes.GetByConfiguration;

public record GetProcessesByConfigurationQuery(
    Guid ConfigurationId,
    JobApplicationProcessStatus? Status = null,
    int PageNumber = 1,
    int PageSize = 10) : IRequest<IResult>;
