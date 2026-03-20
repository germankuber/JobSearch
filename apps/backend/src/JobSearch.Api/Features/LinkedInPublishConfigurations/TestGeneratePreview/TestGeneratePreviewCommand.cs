using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.TestGeneratePreview;

public record TestGeneratePreviewCommand(
    string Url,
    string Instructions) : IRequest<IResult>;
