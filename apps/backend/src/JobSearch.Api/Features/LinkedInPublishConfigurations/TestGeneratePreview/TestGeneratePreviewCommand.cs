using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.TestGeneratePreview;

public record TestGeneratePreviewCommand(
    string Url,
    string Instructions) : IRequest<IResult>;
