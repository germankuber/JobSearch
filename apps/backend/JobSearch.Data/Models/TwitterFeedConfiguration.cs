using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobSearch.Data.Models;

public class TwitterFeedConfiguration
{
    [Key]
    public Guid Id { get; set; }

    // Foreign key to Configuration
    public Guid ConfigurationId { get; set; }

    [ForeignKey(nameof(ConfigurationId))]
    public Configuration Configuration { get; set; } = null!;

    // Keywords filtering
    public List<string> IncludeKeywords { get; set; } = [];
    public List<string> ExcludeKeywords { get; set; } = [];

    // Custom search URL (optional Twitter search URL)
    public string? CustomSearchUrl { get; set; }

    // Like action settings
    public bool LikeEnabled { get; set; } = true;
    public ActionExecutionMode LikeMode { get; set; } = ActionExecutionMode.RequireApproval;

    // Reply action settings
    public bool ReplyEnabled { get; set; } = false;
    public ActionExecutionMode ReplyMode { get; set; } = ActionExecutionMode.RequireApproval;

    // Reply on best response (instead of original tweet)
    public bool ReplyOnBestResponse { get; set; } = false;

    // Retweet action settings
    public bool RetweetEnabled { get; set; } = false;
    public ActionExecutionMode RetweetMode { get; set; } = ActionExecutionMode.RequireApproval;

    // Quote Tweet action settings
    public bool QuoteTweetEnabled { get; set; } = false;
    public ActionExecutionMode QuoteTweetMode { get; set; } = ActionExecutionMode.RequireApproval;

    // Session limits
    public int MaxLikesPerSession { get; set; } = 10;
    public int MaxRepliesPerSession { get; set; } = 5;
    public int MaxRetweetsPerSession { get; set; } = 3;
    public int MaxPostsToProcess { get; set; } = 100;

    // Author interaction rate limiting
    public int MaxInteractionsPerAuthor { get; set; } = 3;
    public int AuthorInteractionWindowMinutes { get; set; } = 10;

    // AI Filtering - General (pre-filter)
    public bool AiFilteringEnabled { get; set; } = false;
    public string? AiFilteringInstructions { get; set; }
    public int AiFilteringThreshold { get; set; } = 70;

    // AI Filtering - Like specific
    public bool AiFilteringLikeEnabled { get; set; } = false;
    public string? AiFilteringLikeInstructions { get; set; }

    // AI Filtering - Reply specific
    public bool AiFilteringReplyEnabled { get; set; } = false;
    public string? AiFilteringReplyInstructions { get; set; }

    // AI Filtering - Retweet specific
    public bool AiFilteringRetweetEnabled { get; set; } = false;
    public string? AiFilteringRetweetInstructions { get; set; }

    // AI Filtering - Quote Tweet specific
    public bool AiFilteringQuoteTweetEnabled { get; set; } = false;
    public string? AiFilteringQuoteTweetInstructions { get; set; }

    // AI Reply generation
    public bool AiReplyEnabled { get; set; } = false;
    public string? AiReplyInstructions { get; set; }

    // Templates
    public List<string> ReplyTemplates { get; set; } = [];
    public List<string> QuoteTweetTemplates { get; set; } = [];

    // Action filters navigation property
    public List<TwitterActionFilter> ActionFilters { get; set; } = [];
}
