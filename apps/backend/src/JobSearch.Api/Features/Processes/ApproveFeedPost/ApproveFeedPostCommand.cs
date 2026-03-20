using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.Processes.ApproveFeedPost;

public record ApproveFeedPostCommand(Guid FeedPostId) : IRequest<IResult>;
