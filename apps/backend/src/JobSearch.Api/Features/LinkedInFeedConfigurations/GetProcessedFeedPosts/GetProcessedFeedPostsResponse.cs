using JobSearch.Data.Models;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.GetProcessedFeedPosts;

public record GetProcessedFeedPostsResponse(
    List<ProcessedFeedPostDto> Posts,
    ProcessedFeedPostsPaginationInfo Pagination);

public record ProcessedFeedPostDto(
    Guid Id,
    string PostUrn,
    string? PostTextPreview,
    LinkedInFeedActionType ActionType,
    LinkedInProcessedFeedPostStatus Status,
    Guid ProcessId,
    DateTime CreatedAt);

public record ProcessedFeedPostsPaginationInfo(
    int PageNumber,
    int PageSize,
    int TotalCount,
    int TotalPages);
