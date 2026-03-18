using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Services.Linkedin.FeedActions;

/// <summary>
/// Repository implementation for tracking actions performed on LinkedIn authors.
/// </summary>
public class LinkedInFeedAuthorActionRepository(ApplicationDbContext dbContext) : ILinkedInFeedAuthorActionRepository
{
    public async Task<bool> IsActionAllowedAsync(
        string authorUrn,
        Guid configurationId,
        LinkedInFeedActionType actionType,
        int cooldownMinutes,
        CancellationToken cancellationToken)
    {
        if (cooldownMinutes <= 0)
            return true; // Cooldown disabled

        var cutoffTime = DateTime.UtcNow.AddMinutes(-cooldownMinutes);

        var recentAction = await dbContext.LinkedInFeedAuthorActions
            .AnyAsync(a =>
                a.AuthorUrn == authorUrn &&
                a.ConfigurationId == configurationId &&
                a.ActionType == actionType &&
                a.PerformedAt > cutoffTime,
                cancellationToken);

        return !recentAction; // Allow if no recent action found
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

    public async Task<TimeSpan?> GetTimeSinceLastActionAsync(
        string authorUrn,
        Guid configurationId,
        LinkedInFeedActionType actionType,
        CancellationToken cancellationToken)
    {
        var lastAction = await dbContext.LinkedInFeedAuthorActions
            .Where(a =>
                a.AuthorUrn == authorUrn &&
                a.ConfigurationId == configurationId &&
                a.ActionType == actionType)
            .OrderByDescending(a => a.PerformedAt)
            .Select(a => (DateTime?)a.PerformedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (lastAction == null)
            return null;

        return DateTime.UtcNow - lastAction.Value;
    }
}
