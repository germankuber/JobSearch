using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.TestFiltering;

public record TestAiFilteringCommand(
    string PostText,
    // General filter instruction (applies to all actions)
    string? GeneralInstructions,
    // Per-action filter instructions (optional)
    string? LikeInstructions,
    string? CommentInstructions,
    string? ShareInstructions,
    string? ShareWithCommentInstructions,
    int Threshold = 70) : IRequest<IResult>;
