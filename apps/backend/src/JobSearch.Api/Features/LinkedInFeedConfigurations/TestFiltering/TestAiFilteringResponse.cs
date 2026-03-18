namespace JobSearch.Api.Features.LinkedInFeedConfigurations.TestFiltering;

public record TestAiFilteringResponse(
    string PostTextPreview,
    int Threshold,
    // General filter result
    int? GeneralScore,
    bool GeneralPassed,
    // Per-action filter results
    int? LikeScore,
    bool LikePassed,
    int? CommentScore,
    bool CommentPassed,
    int? ShareScore,
    bool SharePassed,
    int? ShareWithCommentScore,
    bool ShareWithCommentPassed);

public record ActionFilterResult(
    string Action,
    int? Score,
    bool Passed,
    string? Instructions);
