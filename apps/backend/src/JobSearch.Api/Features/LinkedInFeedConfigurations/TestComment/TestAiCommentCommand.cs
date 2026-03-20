using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.TestComment;

public record TestAiCommentCommand(
    string PostText,
    string Instructions) : IRequest<IResult>;
