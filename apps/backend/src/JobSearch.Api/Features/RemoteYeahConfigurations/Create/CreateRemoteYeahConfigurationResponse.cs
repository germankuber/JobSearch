namespace JobSearch.Api.Features.RemoteYeahConfigurations.Create;

public record CreateRemoteYeahConfigurationResponse(
    Guid Id,
    string Name,
    string? Description,
    string SearchParams,
    int MaxNeedsAnswersBeforeStop,
    DateTime CreatedAt);
