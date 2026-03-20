using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.GlobalConfiguration.Update;

public record UpdateGlobalConfigurationCommand(
    string? OpenAiApiKey) : IRequest<IResult>;
