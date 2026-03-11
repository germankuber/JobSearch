using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.Browser.Test;

public record TestBrowserCommand(string SearchTerm) : IRequest<IResult>;
