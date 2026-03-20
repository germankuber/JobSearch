using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.JobAlerts.GetAllProviders;

public record GetAllJobAlertProvidersQuery : IRequest<IResult>;
