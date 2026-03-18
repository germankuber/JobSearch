using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.Delete;

public record DeleteLinkedInPublishConfigurationCommand(Guid Id) : IRequest<IResult>;
