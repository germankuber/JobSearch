using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.Delete;

public record DeleteLinkedInPublishConfigurationCommand(Guid Id) : IRequest<IResult>;
