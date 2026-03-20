using JobSearch.Data.Models;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.GetProcessedPosts;

public record GetTwitterProcessedPostsResponse(
    List<TwitterProcessedPostDto> Posts,
    TwitterProcessedPostsPaginationInfo Pagination);

public record TwitterProcessedPostDto(
    Guid Id,
    string TweetId,
    string? TweetTextPreview,
    TwitterFeedActionType ActionType,
    TwitterProcessedPostStatus Status,
    string? GeneratedContent,
    Guid ProcessId,
    DateTime CreatedAt);

public record TwitterProcessedPostsPaginationInfo(
    int PageNumber,
    int PageSize,
    int TotalCount,
    int TotalPages);
