using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.JobAlerts.Run;

public record RunJobAlertCommand(Guid Id) : IRequest<IResult>;
