using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.Processes.RejectFeedPost;

public record RejectFeedPostCommand(Guid FeedPostId) : IRequest<IResult>;
