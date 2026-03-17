using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.TestFiltering;

public record TestAiFilteringCommand(
    string PostText,
    string Instructions) : IRequest<IResult>;
