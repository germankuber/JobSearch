namespace JobSearch.Api.Features.Browser.Test;

public record TestBrowserResponse(
    string SearchTerm,
    string FirstResultTitle,
    string FirstResultUrl,
    string? Screenshot,
    long LoadTimeMs,
    DateTime Timestamp);
