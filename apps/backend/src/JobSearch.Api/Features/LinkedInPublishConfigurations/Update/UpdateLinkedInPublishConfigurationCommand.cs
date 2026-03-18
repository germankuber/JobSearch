using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.Update;

public record UpdateLinkedInPublishConfigurationCommand(
    Guid Id,
    string Name,
    string? Comments,
    string Instructions,
    TimeOnly PublishTime,
    bool IsActive) : IRequest<IResult>;
