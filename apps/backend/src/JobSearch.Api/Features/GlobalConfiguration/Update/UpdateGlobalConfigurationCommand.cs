using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.GlobalConfiguration.Update;

public record UpdateGlobalConfigurationCommand(
    string? OpenAiApiKey) : IRequest<IResult>;
