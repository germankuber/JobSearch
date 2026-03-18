using JobSearch.Data.Models;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.GetAuthorActions;

public record AuthorActionDto(
    Guid Id,
    string AuthorUrn,
    string? AuthorName,
    LinkedInFeedActionType ActionType,
    string? PostUrn,
    string? ConfigurationName,
    Guid ConfigurationId,
    DateTime PerformedAt);

public record AuthorSummaryDto(
    string AuthorUrn,
    string? AuthorName,
    int TotalInteractions,
    int LikeCount,
    int CommentCount,
    int ShareCount,
    DateTime LastInteractionAt,
    List<AuthorActionDto> RecentActions);

public record GetAuthorActionsResponse(
    List<AuthorActionDto> Actions,
    List<AuthorSummaryDto> AuthorSummaries,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);
