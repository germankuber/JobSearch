using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.RewriteConfigurations.UpdatePatterns;

public record UpdateRewriteConfigurationPatternsCommand(
    Guid Id,
    string NewContent) : IRequest<IResult>;
