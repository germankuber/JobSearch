using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Services.Linkedin.FeedActions;

/// <summary>
/// Repository implementation for tracking processed LinkedIn feed posts.
/// </summary>
public class LinkedInProcessedFeedPostRepository(ApplicationDbContext dbContext) : ILinkedInProcessedFeedPostRepository
{
    public async Task<bool> IsProcessedAsync(
        string postUrn,
        Guid configurationId,
        LinkedInFeedActionType actionType,
        CancellationToken cancellationToken)
    {
        var hash = LinkedInProcessedFeedPost.ComputePostUrnHash(postUrn);
        return await dbContext.LinkedInProcessedFeedPosts
            .AnyAsync(p =>
                p.PostUrnHash == hash &&
                p.ConfigurationId == configurationId &&
                p.ActionType == actionType,
                cancellationToken);
    }

    public async Task MarkAsProcessedAsync(
        string postUrn,
        string? postTextPreview,
        Guid processId,
        Guid configurationId,
        LinkedInFeedActionType actionType,
        LinkedInProcessedFeedPostStatus status,
        CancellationToken cancellationToken)
    {
        var hash = LinkedInProcessedFeedPost.ComputePostUrnHash(postUrn);

        var existing = await dbContext.LinkedInProcessedFeedPosts
            .FirstOrDefaultAsync(p =>
                p.PostUrnHash == hash &&
                p.ConfigurationId == configurationId &&
                p.ActionType == actionType,
                cancellationToken);

        if (existing != null)
        {
            existing.Status = status;
            existing.ProcessId = processId;
            if (!string.IsNullOrEmpty(postTextPreview))
            {
                existing.PostTextPreview = postTextPreview;
            }
        }
        else
        {
            dbContext.LinkedInProcessedFeedPosts.Add(new LinkedInProcessedFeedPost
            {
                Id = Guid.NewGuid(),
                PostUrn = postUrn,
                PostUrnHash = hash,
                PostTextPreview = postTextPreview?.Length > 200 ? postTextPreview[..200] : postTextPreview,
                ProcessId = processId,
                ConfigurationId = configurationId,
                ActionType = actionType,
                Status = status,
                CreatedAt = DateTime.UtcNow
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<HashSet<string>> GetProcessedHashesAsync(
        Guid configurationId,
        LinkedInFeedActionType actionType,
        CancellationToken cancellationToken)
    {
        var hashes = await dbContext.LinkedInProcessedFeedPosts
            .Where(p => p.ConfigurationId == configurationId && p.ActionType == actionType)
            .Select(p => p.PostUrnHash)
            .ToListAsync(cancellationToken);

        return hashes.ToHashSet();
    }

    public async Task<LinkedInProcessedFeedPost?> GetByHashAsync(
        string postUrnHash,
        Guid configurationId,
        LinkedInFeedActionType actionType,
        CancellationToken cancellationToken) =>
        await dbContext.LinkedInProcessedFeedPosts
            .FirstOrDefaultAsync(p =>
                p.PostUrnHash == postUrnHash &&
                p.ConfigurationId == configurationId &&
                p.ActionType == actionType,
                cancellationToken);
}
