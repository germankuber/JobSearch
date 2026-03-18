using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.TestGenerate;

public record TestGenerateLinkedInPublishContentCommand(
    Guid ConfigurationId,
    string Url) : IRequest<IResult>;
