using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Services.Linkedin.FeedActions;

/// <summary>
/// Repository implementation for tracking actions performed on LinkedIn authors.
/// </summary>
public class LinkedInFeedAuthorActionRepository(ApplicationDbContext dbContext) : ILinkedInFeedAuthorActionRepository
{
    public async Task<bool> IsInteractionAllowedAsync(
        string authorUrn,
        Guid configurationId,
        int maxInteractions,
        int windowMinutes,
        CancellationToken cancellationToken)
    {
        if (maxInteractions <= 0)
            return true; // Rate limit disabled

        var count = await GetInteractionCountInWindowAsync(authorUrn, configurationId, windowMinutes, cancellationToken);
        return count < maxInteractions;
    }

    public async Task<int> GetInteractionCountInWindowAsync(
        string authorUrn,
        Guid configurationId,
        int windowMinutes,
        CancellationToken cancellationToken)
    {
        var cutoffTime = DateTime.UtcNow.AddMinutes(-windowMinutes);

        return await dbContext.LinkedInFeedAuthorActions
            .CountAsync(a =>
                a.AuthorUrn == authorUrn &&
                a.ConfigurationId == configurationId &&
                a.PerformedAt > cutoffTime,
                cancellationToken);
    }

    public async Task RecordActionAsync(
        string authorUrn,
        string? authorName,
        string? postUrn,
        Guid processId,
        Guid configurationId,
        LinkedInFeedActionType actionType,
        CancellationToken cancellationToken)
    {
        dbContext.LinkedInFeedAuthorActions.Add(new LinkedInFeedAuthorAction
        {
            Id = Guid.NewGuid(),
            AuthorUrn = authorUrn,
            AuthorName = authorName?.Length > 200 ? authorName[..200] : authorName,
            PostUrn = postUrn?.Length > 200 ? postUrn[..200] : postUrn,
            ProcessId = processId,
            ConfigurationId = configurationId,
            ActionType = actionType,
            PerformedAt = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
