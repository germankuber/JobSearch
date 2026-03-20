using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.JobAlerts.Get;

public record GetJobAlertConfigurationQuery(Guid Id) : IRequest<IResult>;
