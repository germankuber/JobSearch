using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.Processes.ApproveFeedPost;

public record ApproveFeedPostCommand(Guid FeedPostId) : IRequest<IResult>;
