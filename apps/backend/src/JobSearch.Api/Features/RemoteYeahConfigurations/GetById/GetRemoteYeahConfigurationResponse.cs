namespace JobSearch.Api.Features.RemoteYeahConfigurations.GetById;

public record GetRemoteYeahConfigurationResponse(
    Guid Id,
    string Name,
    string? Description,
    string SearchParams,
    int MaxNeedsAnswersBeforeStop,
    DateTime CreatedAt);
