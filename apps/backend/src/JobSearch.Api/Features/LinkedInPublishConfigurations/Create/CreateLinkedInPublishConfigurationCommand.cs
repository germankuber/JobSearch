using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.Create;

public record CreateLinkedInPublishConfigurationCommand(
    string Name,
    string? Comments,
    string Instructions,
    TimeOnly PublishTime,
    bool IsActive = true) : IRequest<IResult>;
