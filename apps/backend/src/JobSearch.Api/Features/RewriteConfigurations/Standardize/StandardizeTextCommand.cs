using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RewriteConfigurations.Standardize;

public record StandardizeTextCommand(string Text, string? TargetLanguage = null) : IRequest<IResult>;
