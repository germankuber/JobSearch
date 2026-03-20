using JobSearch.Data.Models;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.GetAuthorActions;

public record GetTwitterAuthorActionsResponse(
    List<TwitterAuthorActionDto> Actions,
    AuthorActionsPaginationInfo Pagination);

public record TwitterAuthorActionDto(
    Guid Id,
    string AuthorId,
    string? AuthorUsername,
    TwitterFeedActionType ActionType,
    string? TweetId,
    DateTime PerformedAt);

public record AuthorActionsPaginationInfo(
    int PageNumber,
    int PageSize,
    int TotalCount,
    int TotalPages);
