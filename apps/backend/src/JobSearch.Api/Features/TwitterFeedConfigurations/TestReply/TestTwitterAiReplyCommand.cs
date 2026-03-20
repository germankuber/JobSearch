using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.TestReply;

public record TestTwitterAiReplyCommand(
    string TweetText,
    string Instructions) : IRequest<IResult>;
