using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.RewriteConfigurations.GetById;

public record GetRewriteConfigurationByIdQuery(Guid Id) : IRequest<IResult>;
