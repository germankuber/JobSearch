using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.RewriteConfigurations.Create;

public record CreateRewriteConfigurationCommand(
    string Name,
    string? Description) : IRequest<IResult>;
