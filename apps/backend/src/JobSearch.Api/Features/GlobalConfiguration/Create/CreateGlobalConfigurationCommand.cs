using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.GlobalConfiguration.Create;

public record CreateGlobalConfigurationCommand(
    string? OpenAiApiKey) : IRequest<IResult>;
