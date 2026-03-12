using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedinConfigurations.GetById;

public record GetLinkedinConfigurationQuery(Guid Id) : IRequest<IResult>;
