namespace JobSearch.Api.Features.TwitterFeedConfigurations.TestFiltering;

public record TestTwitterAiFilteringResponse(
    int? GeneralScore,
    int? LikeScore,
    int? ReplyScore,
    int? RetweetScore,
    int? QuoteTweetScore);
