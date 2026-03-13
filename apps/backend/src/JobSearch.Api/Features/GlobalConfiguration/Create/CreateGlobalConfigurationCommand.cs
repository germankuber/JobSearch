using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.GlobalConfiguration.Create;

public record CreateGlobalConfigurationCommand(
    string? OpenAiApiKey) : IRequest<IResult>;
