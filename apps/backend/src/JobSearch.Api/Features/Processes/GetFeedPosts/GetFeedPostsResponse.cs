using JobSearch.Data.Models;

namespace JobSearch.Api.Features.Processes.GetFeedPosts;

public record GetFeedPostsResponse(
    List<FeedPostDto> FeedPosts,
    FeedPostsPaginationInfo Pagination);

public record FeedPostDto(
    Guid Id,
    string PostUrn,
    string? PostTextPreview,
    LinkedInFeedActionType ActionType,
    LinkedInProcessedFeedPostStatus Status,
    DateTime CreatedAt);

public record FeedPostsPaginationInfo(
    int PageNumber,
    int PageSize,
    int TotalCount,
    int TotalPages);
