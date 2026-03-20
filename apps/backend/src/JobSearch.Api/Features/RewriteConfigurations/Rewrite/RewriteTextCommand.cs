using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RewriteConfigurations.Rewrite;

public record RewriteTextCommand(
    Guid ConfigurationId,
    string Text,
    string TargetLanguage) : IRequest<IResult>;
