using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.TestReply;

public record TestTwitterAiReplyCommand(
    string TweetText,
    string Instructions) : IRequest<IResult>;
