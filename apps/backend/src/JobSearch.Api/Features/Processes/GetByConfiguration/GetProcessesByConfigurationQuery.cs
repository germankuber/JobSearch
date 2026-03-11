using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.Processes.GetByConfiguration;

public record GetProcessesByConfigurationQuery(Guid ConfigurationId) : IRequest<IResult>;
