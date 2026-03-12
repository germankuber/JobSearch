using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.RemoteYeahConfigurations.Create;

public record CreateRemoteYeahConfigurationCommand(
    string Name,
    string? Description,
    string SearchParams,
    int MaxNeedsAnswersBeforeStop = 2) : IRequest<IResult>;
