using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RewriteConfigurations.Create;

public record CreateRewriteConfigurationCommand(
    string Name,
    string? Description) : IRequest<IResult>;
