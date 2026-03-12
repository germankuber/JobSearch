using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.RemoteYeahConfigurations.GetById;

public record GetRemoteYeahConfigurationQuery(Guid Id) : IRequest<IResult>;
