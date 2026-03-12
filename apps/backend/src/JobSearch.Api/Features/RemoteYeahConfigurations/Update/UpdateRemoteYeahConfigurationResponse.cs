namespace JobSearch.Api.Features.RemoteYeahConfigurations.Update;

public record UpdateRemoteYeahConfigurationResponse(
    Guid Id,
    string Name,
    string? Description,
    string SearchParams,
    int MaxNeedsAnswersBeforeStop,
    DateTime CreatedAt);
