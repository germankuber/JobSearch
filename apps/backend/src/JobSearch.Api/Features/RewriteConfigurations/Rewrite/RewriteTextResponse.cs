namespace JobSearch.Api.Features.RewriteConfigurations.Rewrite;

public record RewriteTextResponse(
    string OriginalText,
    string RewrittenText,
    Guid ConfigurationId,
    string ConfigurationName);
