using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedinConfigurations.GetById;

public record GetLinkedinConfigurationQuery(Guid Id) : IRequest<IResult>;
