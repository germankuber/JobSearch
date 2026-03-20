using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RewriteConfigurations.GetAll;

public record GetAllRewriteConfigurationsQuery : IRequest<IResult>;
