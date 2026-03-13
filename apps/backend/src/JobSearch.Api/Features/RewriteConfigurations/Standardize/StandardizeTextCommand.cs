using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.RewriteConfigurations.Standardize;

public record StandardizeTextCommand(string Text) : IRequest<IResult>;
