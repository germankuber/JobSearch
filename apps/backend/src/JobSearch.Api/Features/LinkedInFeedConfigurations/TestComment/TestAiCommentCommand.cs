using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.TestComment;

public record TestAiCommentCommand(
    string PostText,
    string Instructions) : IRequest<IResult>;
