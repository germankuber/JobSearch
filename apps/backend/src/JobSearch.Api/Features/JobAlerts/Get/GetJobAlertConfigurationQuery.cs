using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.JobAlerts.Get;

public record GetJobAlertConfigurationQuery(Guid Id) : IRequest<IResult>;
