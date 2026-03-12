using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.Processes.RejectFeedPost;

public record RejectFeedPostCommand(Guid FeedPostId) : IRequest<IResult>;
