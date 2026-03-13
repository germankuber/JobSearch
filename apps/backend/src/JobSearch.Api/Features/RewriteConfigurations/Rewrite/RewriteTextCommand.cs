using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.RewriteConfigurations.Rewrite;

public record RewriteTextCommand(
    Guid ConfigurationId,
    string Text,
    string TargetLanguage) : IRequest<IResult>;
