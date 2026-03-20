using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.JobAlerts.GetAll;

public record GetAllJobAlertConfigurationsQuery : IRequest<IResult>;
