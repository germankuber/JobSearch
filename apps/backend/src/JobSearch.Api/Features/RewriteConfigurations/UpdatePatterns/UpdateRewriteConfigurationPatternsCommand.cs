using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RewriteConfigurations.UpdatePatterns;

public record UpdateRewriteConfigurationPatternsCommand(
    Guid Id,
    string NewContent) : IRequest<IResult>;
