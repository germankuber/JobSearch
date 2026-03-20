using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.Create;

public record CreateLinkedInPublishConfigurationCommand(
    string Name,
    string? Comments,
    string Instructions,
    TimeOnly PublishTime,
    bool IsActive = true) : IRequest<IResult>;
