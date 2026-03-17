namespace JobSearch.Api.Features.LinkedInFeedConfigurations.TestFiltering;

public record TestAiFilteringResponse(
    int RelevancePercentage,
    string PostTextPreview);
