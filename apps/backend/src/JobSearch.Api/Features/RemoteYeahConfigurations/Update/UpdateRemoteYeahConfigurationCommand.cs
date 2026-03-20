using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RemoteYeahConfigurations.Update;

public record UpdateRemoteYeahConfigurationCommand(
    Guid Id,
    string Name,
    string? Description,
    string SearchParams,
    int MaxNeedsAnswersBeforeStop) : IRequest<IResult>;
