using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.Configurations.Execute;

public record ExecuteConfigurationCommand(Guid Id) : IRequest<IResult>;
