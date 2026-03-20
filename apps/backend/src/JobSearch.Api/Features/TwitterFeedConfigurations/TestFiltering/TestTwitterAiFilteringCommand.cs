using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.TestFiltering;

public record TestTwitterAiFilteringCommand(
    string TweetText,
    string? GeneralInstructions,
    string? LikeInstructions,
    string? ReplyInstructions,
    string? RetweetInstructions,
    string? QuoteTweetInstructions) : IRequest<IResult>;
