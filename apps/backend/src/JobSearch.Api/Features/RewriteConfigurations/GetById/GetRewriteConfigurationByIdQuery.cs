using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RewriteConfigurations.GetById;

public record GetRewriteConfigurationByIdQuery(Guid Id) : IRequest<IResult>;
