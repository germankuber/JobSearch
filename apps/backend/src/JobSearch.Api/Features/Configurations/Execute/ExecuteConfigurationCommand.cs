using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.Configurations.Execute;

public record ExecuteConfigurationCommand(Guid Id) : IRequest<IResult>;
