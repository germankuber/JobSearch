using JobSearch.Data.Models;

namespace JobSearch.Api.Features.Processes.ApproveFeedPost;

public record ApproveFeedPostResponse(Guid Id, LinkedInProcessedFeedPostStatus Status);
