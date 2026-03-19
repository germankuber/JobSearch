using JobSearch.Data.Models;

namespace JobSearch.Api.Extensions;

public static class ActionFilterExtensions
{
    /// <summary>
    /// Gets a specific filter by action type and filter type.
    /// </summary>
    public static ActionFilter? GetFilter(
        this LinkedInFeedConfiguration config,
        ActionFilterType actionType,
        FilterType filterType) =>
        config.ActionFilters.FirstOrDefault(f =>
            f.ActionType == actionType && f.FilterType == filterType);

    /// <summary>
    /// Gets the AI filter for a specific action type.
    /// </summary>
    public static ActionFilter? GetAiFilter(
        this LinkedInFeedConfiguration config,
        ActionFilterType actionType) =>
        config.GetFilter(actionType, FilterType.AI);

    /// <summary>
    /// Gets the MinLikes filter for a specific action type.
    /// </summary>
    public static ActionFilter? GetMinLikesFilter(
        this LinkedInFeedConfiguration config,
        ActionFilterType actionType) =>
        config.GetFilter(actionType, FilterType.MinLikes);

    /// <summary>
    /// Gets the MinComments filter for a specific action type.
    /// </summary>
    public static ActionFilter? GetMinCommentsFilter(
        this LinkedInFeedConfiguration config,
        ActionFilterType actionType) =>
        config.GetFilter(actionType, FilterType.MinComments);

    /// <summary>
    /// Checks if the post passes the AI filter for the specified action.
    /// Returns true if filter is not enabled or if score meets threshold.
    /// </summary>
    public static bool PassesAiFilter(
        this LinkedInFeedConfiguration config,
        ActionFilterType actionType,
        int? score)
    {
        var filter = config.GetAiFilter(actionType);
        if (filter == null || !filter.Enabled) return true;
        if (score == null) return true;
        return score.Value >= filter.Threshold;
    }

    /// <summary>
    /// Checks if the post passes the MinLikes filter for the specified action.
    /// Returns true if filter is not enabled or if like count meets minimum.
    /// </summary>
    public static bool PassesMinLikesFilter(
        this LinkedInFeedConfiguration config,
        ActionFilterType actionType,
        int likeCount)
    {
        var filter = config.GetMinLikesFilter(actionType);
        if (filter == null || !filter.Enabled) return true;
        return likeCount >= (filter.MinValue ?? 0);
    }

    /// <summary>
    /// Checks if the post passes the MinComments filter for the specified action.
    /// Returns true if filter is not enabled or if comment count meets minimum.
    /// </summary>
    public static bool PassesMinCommentsFilter(
        this LinkedInFeedConfiguration config,
        ActionFilterType actionType,
        int commentCount)
    {
        var filter = config.GetMinCommentsFilter(actionType);
        if (filter == null || !filter.Enabled) return true;
        return commentCount >= (filter.MinValue ?? 0);
    }

    /// <summary>
    /// Checks if the post passes all filters for the specified action.
    /// </summary>
    public static bool PassesAllFilters(
        this LinkedInFeedConfiguration config,
        ActionFilterType actionType,
        int? aiScore,
        int likeCount,
        int commentCount)
    {
        if (!config.PassesAiFilter(actionType, aiScore)) return false;
        if (!config.PassesMinLikesFilter(actionType, likeCount)) return false;
        if (!config.PassesMinCommentsFilter(actionType, commentCount)) return false;
        return true;
    }

    /// <summary>
    /// Maps an action name string to ActionFilterType enum.
    /// </summary>
    public static ActionFilterType ToActionFilterType(this string actionName) =>
        actionName switch
        {
            "Like" => ActionFilterType.Like,
            "Comment" => ActionFilterType.Comment,
            "Repost" => ActionFilterType.Share,
            "RepostWithComment" => ActionFilterType.ShareWithComment,
            _ => ActionFilterType.General
        };
}
