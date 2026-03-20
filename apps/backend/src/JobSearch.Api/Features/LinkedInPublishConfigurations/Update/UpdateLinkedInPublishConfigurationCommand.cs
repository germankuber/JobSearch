using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.Update;

public record UpdateLinkedInPublishConfigurationCommand(
    Guid Id,
    string Name,
    string? Comments,
    string Instructions,
    TimeOnly PublishTime,
    bool IsActive) : IRequest<IResult>;
