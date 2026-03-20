using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.GlobalConfiguration.Get;

public record GetGlobalConfigurationQuery() : IRequest<IResult>;
