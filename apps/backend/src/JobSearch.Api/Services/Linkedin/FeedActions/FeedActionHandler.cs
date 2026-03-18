using JobSearch.Api.Interfaces;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin.FeedActions;

/// <summary>
/// Result of processing all actions on a single post.
/// </summary>
public record PostActionResults(
    int PostIndex,
    string? PostUrn,
    List<FeedActionResult> Results)
{
    public bool HasAnySuccess => Results.Any(r => r.Success);
    public bool AllFailed => Results.All(r => !r.Success);
    public int SuccessCount => Results.Count(r => r.Success && !r.RequiresApproval);
    public int ApprovalCount => Results.Count(r => r.RequiresApproval);
    public int FailureCount => Results.Count(r => !r.Success);
}

/// <summary>
/// Tracks the current state of feed action execution across all posts.
/// </summary>
public record FeedActionState
{
    public int TotalLikes { get; set; }
    public int TotalComments { get; set; }
    public int TotalShares { get; set; }
    public int TotalApprovals { get; set; }
    public int TotalFailures { get; set; }

    public bool AllLimitsReached(LinkedInFeedConfiguration config) =>
        (!config.LikeEnabled || TotalLikes >= config.MaxLikesPerSession) &&
        (!config.CommentEnabled || TotalComments >= config.MaxCommentsPerSession) &&
        (!config.ShareEnabled || TotalShares >= config.MaxSharesPerSession) &&
        (!config.ShareWithCommentEnabled || TotalShares >= config.MaxSharesPerSession);
}

/// <summary>
/// Orchestrates the execution of all feed actions on posts.
/// Manages action ordering, limit checking, and result aggregation.
/// </summary>
public interface IFeedActionHandler
{
    /// <summary>
    /// Executes all enabled actions on a single post.
    /// </summary>
    Task<PostActionResults> ExecuteActionsAsync(FeedActionContext context, CancellationToken cancellationToken);

    /// <summary>
    /// Checks if all action limits have been reached.
    /// </summary>
    bool AllLimitsReached(LinkedInFeedConfiguration config);

    /// <summary>
    /// Gets the current action state.
    /// </summary>
    FeedActionState GetState();

    /// <summary>
    /// Resets all action counters for a new session.
    /// </summary>
    void Reset();
}

/// <summary>
/// Implementation of IFeedActionHandler that orchestrates feed actions.
/// </summary>
public class FeedActionHandler(
    IEnumerable<IFeedAction> actions,
    ILinkedInProcessedFeedPostRepository processedPostRepository,
    ILinkedInFeedAuthorActionRepository authorActionRepository,
    IStructuredLogger<FeedActionHandler> logger) : IFeedActionHandler
{
    private readonly List<IFeedAction> _actions = actions
        .OrderBy(a => a.Priority)
        .ToList();

    private readonly FeedActionState _state = new();

    public async Task<PostActionResults> ExecuteActionsAsync(FeedActionContext context, CancellationToken cancellationToken)
    {
        var results = new List<FeedActionResult>();

        logger.LogInformationEvent("feed-action-handler", "processing_post",
            ("PostIndex", context.PostIndex),
            ("PostUrn", context.PostUrn ?? "unknown"),
            ("EnabledActions", string.Join(", ", _actions.Where(a => a.IsEnabled(context.Config)).Select(a => a.Name))));

        foreach (var action in _actions)
        {
            if (!action.IsEnabled(context.Config))
            {
                logger.LogInformationEvent("feed-action-handler", "action_disabled",
                    ("Action", action.Name));
                continue;
            }

            if (action.HasReachedLimit(context.Config))
            {
                logger.LogInformationEvent("feed-action-handler", "action_limit_reached",
                    ("Action", action.Name),
                    ("Current", action.GetCurrentCount()),
                    ("Max", action.GetMaxCount(context.Config)));
                continue;
            }

            // Check per-action AI filtering
            if (!PassesActionAiFilter(action.Name, context))
            {
                logger.LogInformationEvent("feed-action-handler", "action_filtered_by_ai",
                    ("Action", action.Name),
                    ("PostUrn", context.PostUrn ?? "unknown"));
                continue;
            }

            // Check author cooldown - avoid performing actions too frequently on same author
            var actionType = MapActionNameToType(action.Name);
            if (!string.IsNullOrEmpty(context.AuthorUrn) &&
                context.Config.AuthorCooldownMinutes > 0 &&
                !await authorActionRepository.IsActionAllowedAsync(
                    context.AuthorUrn,
                    context.Config.ConfigurationId,
                    actionType,
                    context.Config.AuthorCooldownMinutes,
                    cancellationToken))
            {
                var timeSinceLastAction = await authorActionRepository.GetTimeSinceLastActionAsync(
                    context.AuthorUrn,
                    context.Config.ConfigurationId,
                    actionType,
                    cancellationToken);

                logger.LogInformationEvent("feed-action-handler", "action_blocked_by_cooldown",
                    ("Action", action.Name),
                    ("AuthorUrn", context.AuthorUrn),
                    ("AuthorName", context.AuthorName ?? "unknown"),
                    ("CooldownMinutes", context.Config.AuthorCooldownMinutes),
                    ("TimeSinceLastAction", timeSinceLastAction?.TotalMinutes.ToString("F1") ?? "unknown"));
                continue;
            }

            // Check if this post was already processed for this action
            if (!string.IsNullOrEmpty(context.PostUrn) &&
                await processedPostRepository.IsProcessedAsync(
                    context.PostUrn,
                    context.Config.ConfigurationId,
                    actionType,
                    cancellationToken))
            {
                logger.LogInformationEvent("feed-action-handler", "action_already_processed",
                    ("Action", action.Name),
                    ("PostUrn", context.PostUrn));
                results.Add(new FeedActionResult(false, action.Name, Error: "Already processed"));
                continue;
            }

            var result = await action.ExecuteAsync(context, cancellationToken);
            results.Add(result);

            // Save to database before updating state (persist first, then publish)
            if (result.Success && !string.IsNullOrEmpty(context.PostUrn))
            {
                var status = result.RequiresApproval
                    ? LinkedInProcessedFeedPostStatus.PendingApproval
                    : LinkedInProcessedFeedPostStatus.Executed;

                var postTextPreview = context.PostText?.Length > 200
                    ? context.PostText[..200]
                    : context.PostText;

                await processedPostRepository.MarkAsProcessedAsync(
                    context.PostUrn,
                    postTextPreview,
                    context.ProcessId,
                    context.Config.ConfigurationId,
                    actionType,
                    status,
                    cancellationToken);

                logger.LogInformationEvent("feed-action-handler", "action_persisted",
                    ("Action", action.Name),
                    ("PostUrn", context.PostUrn),
                    ("PostUrnHash", LinkedInProcessedFeedPost.ComputePostUrnHash(context.PostUrn)),
                    ("Status", status.ToString()));

                // Record author action for cooldown tracking (only for executed actions, not approvals)
                if (!result.RequiresApproval && !string.IsNullOrEmpty(context.AuthorUrn))
                {
                    await authorActionRepository.RecordActionAsync(
                        context.AuthorUrn,
                        context.AuthorName,
                        context.PostUrn,
                        context.ProcessId,
                        context.Config.ConfigurationId,
                        actionType,
                        cancellationToken);

                    logger.LogInformationEvent("feed-action-handler", "author_action_recorded",
                        ("Action", action.Name),
                        ("AuthorUrn", context.AuthorUrn),
                        ("AuthorName", context.AuthorName ?? "unknown"));
                }
            }

            UpdateState(action, result);

            // Delay after each successful interaction to observe behavior
            if (result.Success && !result.RequiresApproval)
            {
                logger.LogInformationEvent("feed-action-handler", "waiting_after_interaction",
                    ("Action", action.Name),
                    ("DelayMs", 5000));
                await context.Page.WaitAsync(5000, cancellationToken);
            }
        }

        var postResults = new PostActionResults(context.PostIndex, context.PostUrn, results);

        logger.LogInformationEvent("feed-action-handler", "post_processed",
            ("PostIndex", context.PostIndex),
            ("SuccessCount", postResults.SuccessCount),
            ("ApprovalCount", postResults.ApprovalCount),
            ("FailureCount", postResults.FailureCount));

        return postResults;
    }

    private static LinkedInFeedActionType MapActionNameToType(string actionName) =>
        actionName switch
        {
            "Like" => LinkedInFeedActionType.Like,
            "Comment" => LinkedInFeedActionType.Comment,
            "Repost" => LinkedInFeedActionType.Repost,
            "RepostWithComment" => LinkedInFeedActionType.RepostWithComment,
            _ => throw new ArgumentException($"Unknown action name: {actionName}")
        };

    public bool AllLimitsReached(LinkedInFeedConfiguration config) =>
        _actions
            .Where(a => a.IsEnabled(config))
            .All(a => a.HasReachedLimit(config));

    public FeedActionState GetState() => _state;

    public void Reset()
    {
        _state.TotalLikes = 0;
        _state.TotalComments = 0;
        _state.TotalShares = 0;
        _state.TotalApprovals = 0;
        _state.TotalFailures = 0;
    }

    private void UpdateState(IFeedAction action, FeedActionResult result)
    {
        if (result.RequiresApproval)
        {
            _state.TotalApprovals++;
            return;
        }

        if (!result.Success)
        {
            _state.TotalFailures++;
            return;
        }

        switch (action.Name)
        {
            case "Like":
                _state.TotalLikes++;
                break;
            case "Comment":
                _state.TotalComments++;
                break;
            case "Repost":
            case "RepostWithComment":
                _state.TotalShares++;
                break;
        }
    }

    /// <summary>
    /// Checks if the action passes its per-action AI filter.
    /// Returns true if the action should proceed (either no filter configured or score passes threshold).
    /// </summary>
    private static bool PassesActionAiFilter(string actionName, FeedActionContext context)
    {
        var config = context.Config;
        var scores = context.AiFilterScores;
        var threshold = config.AiFilteringThreshold;

        // If no scores provided, action passes (AI filtering was skipped)
        if (scores == null) return true;

        return actionName switch
        {
            "Like" => !config.AiFilteringLikeEnabled ||
                      scores.LikeScore is null ||
                      scores.LikeScore.Value >= threshold,

            "Comment" => !config.AiFilteringCommentEnabled ||
                         scores.CommentScore is null ||
                         scores.CommentScore.Value >= threshold,

            "Repost" => !config.AiFilteringShareEnabled ||
                        scores.ShareScore is null ||
                        scores.ShareScore.Value >= threshold,

            "RepostWithComment" => !config.AiFilteringShareWithCommentEnabled ||
                                   scores.ShareWithCommentScore is null ||
                                   scores.ShareWithCommentScore.Value >= threshold,

            _ => true // Unknown action types pass by default
        };
    }
}
