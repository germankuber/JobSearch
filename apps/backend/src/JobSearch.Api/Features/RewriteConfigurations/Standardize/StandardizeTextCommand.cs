using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.RewriteConfigurations.Standardize;

public record StandardizeTextCommand(string Text, string? TargetLanguage = null) : IRequest<IResult>;
