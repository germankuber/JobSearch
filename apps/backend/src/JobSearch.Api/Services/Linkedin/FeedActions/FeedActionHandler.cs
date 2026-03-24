using JobSearch.Api.Extensions;
using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.AI;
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

            // Check all action filters (AI, MinLikes, MinComments)
            if (!PassesActionFilters(action.Name, context))
            {
                logger.LogInformationEvent("feed-action-handler", "action_filtered",
                    ("Action", action.Name),
                    ("PostUrn", context.PostUrn ?? "unknown"),
                    ("PostLikeCount", context.PostLikeCount),
                    ("PostCommentCount", context.PostCommentCount));
                continue;
            }

            var actionType = MapActionNameToType(action.Name);

            // Check if this post was already processed for this action
            // Use CancellationToken.None for DB operations - they should always complete
            if (!string.IsNullOrEmpty(context.PostUrn) &&
                await processedPostRepository.IsProcessedAsync(
                    context.PostUrn,
                    context.Config.ConfigurationId,
                    actionType,
                    CancellationToken.None))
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

                var sanitizedText = context.PostText?.SanitizeForDatabase();
                var postTextPreview = sanitizedText?.Length > 200
                    ? sanitizedText[..200]
                    : sanitizedText;

                // Use CancellationToken.None for DB operations - they should always complete
                await processedPostRepository.MarkAsProcessedAsync(
                    context.PostUrn,
                    postTextPreview,
                    context.ProcessId,
                    context.Config.ConfigurationId,
                    actionType,
                    status,
                    CancellationToken.None);

                logger.LogInformationEvent("feed-action-handler", "action_persisted",
                    ("Action", action.Name),
                    ("PostUrn", context.PostUrn),
                    ("PostUrnHash", LinkedInProcessedFeedPost.ComputePostUrnHash(context.PostUrn)),
                    ("Status", status.ToString()));

                // Record author action for cooldown tracking (only for executed actions, not approvals)
                // Use CancellationToken.None for DB operations - they should always complete
                if (!result.RequiresApproval && !string.IsNullOrEmpty(context.AuthorUrn))
                {
                    await authorActionRepository.RecordActionAsync(
                        context.AuthorUrn,
                        context.AuthorName,
                        context.PostUrn,
                        context.ProcessId,
                        context.Config.ConfigurationId,
                        actionType,
                        CancellationToken.None);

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
    /// Checks if the action passes all its filters (AI, MinLikes, MinComments).
    /// Returns true if the action should proceed.
    /// </summary>
    private bool PassesActionFilters(string actionName, FeedActionContext context)
    {
        var config = context.Config;
        var actionType = actionName.ToActionFilterType();

        // Get the AI score for this action type
        var aiScore = GetAiScoreForAction(actionName, context.AiFilterScores);

        logger.LogInformationEvent("feed-action-handler", "checking_action_filters",
            ("Action", actionName),
            ("ActionType", actionType.ToString()),
            ("PostLikeCount", context.PostLikeCount),
            ("PostCommentCount", context.PostCommentCount),
            ("AiScore", aiScore?.ToString() ?? "null"),
            ("ActionFiltersCount", config.ActionFilters?.Count ?? 0));

        // Log each filter check
        var minLikesFilter = config.GetMinLikesFilter(actionType);
        var minCommentsFilter = config.GetMinCommentsFilter(actionType);
        var aiFilter = config.GetAiFilter(actionType);

        logger.LogInformationEvent("feed-action-handler", "action_filters_details",
            ("Action", actionName),
            ("MinLikesFilter_Exists", minLikesFilter != null),
            ("MinLikesFilter_Enabled", minLikesFilter?.Enabled ?? false),
            ("MinLikesFilter_MinValue", minLikesFilter?.MinValue ?? 0),
            ("MinCommentsFilter_Exists", minCommentsFilter != null),
            ("MinCommentsFilter_Enabled", minCommentsFilter?.Enabled ?? false),
            ("MinCommentsFilter_MinValue", minCommentsFilter?.MinValue ?? 0),
            ("AiFilter_Exists", aiFilter != null),
            ("AiFilter_Enabled", aiFilter?.Enabled ?? false));

        // Check each filter individually with logging
        var passesMinLikes = config.PassesMinLikesFilter(actionType, context.PostLikeCount);
        var passesMinComments = config.PassesMinCommentsFilter(actionType, context.PostCommentCount);
        var passesAi = config.PassesAiFilter(actionType, aiScore);

        logger.LogInformationEvent("feed-action-handler", "action_filter_results",
            ("Action", actionName),
            ("PassesMinLikes", passesMinLikes),
            ("PassesMinComments", passesMinComments),
            ("PassesAi", passesAi));

        // Check new action filters (from ActionFilters collection)
        if (!passesMinLikes || !passesMinComments || !passesAi)
        {
            logger.LogInformationEvent("feed-action-handler", "action_blocked_by_filter",
                ("Action", actionName),
                ("BlockedByMinLikes", !passesMinLikes),
                ("BlockedByMinComments", !passesMinComments),
                ("BlockedByAi", !passesAi),
                ("PostLikes", context.PostLikeCount),
                ("PostComments", context.PostCommentCount),
                ("RequiredMinLikes", minLikesFilter?.MinValue ?? 0),
                ("RequiredMinComments", minCommentsFilter?.MinValue ?? 0));
            return false;
        }

        // Also check legacy per-action AI filtering for backward compatibility
        if (!PassesLegacyActionAiFilter(actionName, context))
        {
            logger.LogInformationEvent("feed-action-handler", "action_blocked_by_legacy_ai_filter",
                ("Action", actionName));
            return false;
        }

        return true;
    }

    /// <summary>
    /// Gets the AI score for a specific action from the multi-filter result.
    /// </summary>
    private static int? GetAiScoreForAction(string actionName, MultiFilterResult? scores)
    {
        if (scores == null) return null;

        return actionName switch
        {
            "Like" => scores.LikeScore,
            "Comment" => scores.CommentScore,
            "Repost" => scores.ShareScore,
            "RepostWithComment" => scores.ShareWithCommentScore,
            _ => scores.GeneralScore
        };
    }

    /// <summary>
    /// Checks legacy per-action AI filter for backward compatibility.
    /// </summary>
    private static bool PassesLegacyActionAiFilter(string actionName, FeedActionContext context)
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
