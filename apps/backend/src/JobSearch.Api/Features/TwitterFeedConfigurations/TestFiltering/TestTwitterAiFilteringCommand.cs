using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.TestFiltering;

public record TestTwitterAiFilteringCommand(
    string TweetText,
    string? GeneralInstructions,
    string? LikeInstructions,
    string? ReplyInstructions,
    string? RetweetInstructions,
    string? QuoteTweetInstructions) : IRequest<IResult>;
