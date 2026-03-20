using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.TestGenerate;

public record TestGenerateLinkedInPublishContentCommand(
    Guid ConfigurationId,
    string Url) : IRequest<IResult>;
