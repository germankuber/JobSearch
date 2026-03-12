using JobSearch.Data.Models;

namespace JobSearch.Api.Features.Processes.RejectFeedPost;

public record RejectFeedPostResponse(Guid Id, LinkedInProcessedFeedPostStatus Status);
