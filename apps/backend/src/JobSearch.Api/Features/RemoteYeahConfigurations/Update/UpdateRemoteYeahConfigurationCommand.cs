using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.RemoteYeahConfigurations.Update;

public record UpdateRemoteYeahConfigurationCommand(
    Guid Id,
    string Name,
    string? Description,
    string SearchParams,
    int MaxNeedsAnswersBeforeStop) : IRequest<IResult>;
