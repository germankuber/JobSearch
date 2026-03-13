using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.GlobalConfiguration.Get;

public record GetGlobalConfigurationQuery() : IRequest<IResult>;
