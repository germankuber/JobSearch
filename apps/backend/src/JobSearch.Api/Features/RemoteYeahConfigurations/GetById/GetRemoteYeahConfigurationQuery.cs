using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RemoteYeahConfigurations.GetById;

public record GetRemoteYeahConfigurationQuery(Guid Id) : IRequest<IResult>;
