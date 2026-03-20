namespace JobSearch.Data.Models;

public class LinkedInFeedConfiguration
{
    public Guid Id { get; set; }

    /// <summary>
    /// Keywords to include. Posts containing these keywords will be acted upon.
    /// </summary>
    public List<string> IncludeKeywords { get; set; } = [];

    /// <summary>
    /// Keywords to exclude. Posts containing these keywords will be skipped.
    /// </summary>
    public List<string> ExcludeKeywords { get; set; } = [];

    // Like action settings
    public bool LikeEnabled { get; set; }
    public ActionExecutionMode LikeMode { get; set; } = ActionExecutionMode.RequireApproval;

    // Comment action settings
    public bool CommentEnabled { get; set; }
    public ActionExecutionMode CommentMode { get; set; } = ActionExecutionMode.RequireApproval;

    /// <summary>
    /// When enabled, instead of commenting directly on the post, find the comment
    /// with the most reactions/likes and reply to that comment.
    /// </summary>
    public bool CommentOnBestResponse { get; set; }

    // Share action settings
    public bool ShareEnabled { get; set; }
    public ActionExecutionMode ShareMode { get; set; } = ActionExecutionMode.RequireApproval;

    // Share with comment action settings
    public bool ShareWithCommentEnabled { get; set; }
    public ActionExecutionMode ShareWithCommentMode { get; set; } = ActionExecutionMode.RequireApproval;

    // Session limits
    public int MaxLikesPerSession { get; set; } = 10;
    public int MaxCommentsPerSession { get; set; } = 5;
    public int MaxSharesPerSession { get; set; } = 3;

    /// <summary>
    /// Maximum number of posts to process before stopping.
    /// </summary>
    public int MaxPostsToProcess { get; set; } = 100;

    /// <summary>
    /// Maximum number of interactions allowed with the same author within the time window.
    /// Default: 3 interactions. Set to 0 to disable the limit.
    /// </summary>
    public int MaxInteractionsPerAuthor { get; set; } = 3;

    /// <summary>
    /// Time window in minutes for counting interactions with the same author.
    /// Default: 10 minutes.
    /// </summary>
    public int AuthorInteractionWindowMinutes { get; set; } = 10;

    /// <summary>
    /// Optional custom LinkedIn URL to navigate to instead of the default feed.
    /// Example: https://www.linkedin.com/search/results/all/?keywords=blockchain%20hiring
    /// Must contain "linkedin" in the URL.
    /// </summary>
    public string? CustomSearchUrl { get; set; }

    // AI Filtering settings - General
    /// <summary>
    /// Enable AI-based filtering to evaluate post relevance beyond keyword matching.
    /// </summary>
    public bool AiFilteringEnabled { get; set; }

    /// <summary>
    /// General instructions for the AI to evaluate if a post is relevant.
    /// This filter applies to ALL actions. Posts that fail this filter are skipped entirely.
    /// Example: "Evaluate if this post genuinely discusses blockchain development, smart contracts or DeFi."
    /// </summary>
    public string? AiFilteringInstructions { get; set; }

    /// <summary>
    /// Minimum relevance percentage (0-100) required to process the post.
    /// Example: 65 means posts with 65% or higher relevance will be processed.
    /// </summary>
    public int AiFilteringThreshold { get; set; } = 70;

    // AI Filtering settings - Per Action
    /// <summary>
    /// Enable AI filtering specifically for Like action.
    /// </summary>
    public bool AiFilteringLikeEnabled { get; set; }

    /// <summary>
    /// Instructions for AI to evaluate if this post should be liked.
    /// Example: "Like if the author is influential or the content provides unique value."
    /// </summary>
    public string? AiFilteringLikeInstructions { get; set; }

    /// <summary>
    /// Enable AI filtering specifically for Comment action.
    /// </summary>
    public bool AiFilteringCommentEnabled { get; set; }

    /// <summary>
    /// Instructions for AI to evaluate if this post should be commented on.
    /// Example: "Comment if I can add technical value to the conversation."
    /// </summary>
    public string? AiFilteringCommentInstructions { get; set; }

    /// <summary>
    /// Enable AI filtering specifically for Share action.
    /// </summary>
    public bool AiFilteringShareEnabled { get; set; }

    /// <summary>
    /// Instructions for AI to evaluate if this post should be shared.
    /// Example: "Share if it's highly relevant for my professional network."
    /// </summary>
    public string? AiFilteringShareInstructions { get; set; }

    /// <summary>
    /// Enable AI filtering specifically for Share with Comment action.
    /// </summary>
    public bool AiFilteringShareWithCommentEnabled { get; set; }

    /// <summary>
    /// Instructions for AI to evaluate if this post should be shared with a comment.
    /// Example: "Share with comment if I have unique insights to add."
    /// </summary>
    public string? AiFilteringShareWithCommentInstructions { get; set; }

    // AI Comment generation settings
    /// <summary>
    /// Enable AI-generated comments instead of using templates.
    /// </summary>
    public bool AiCommentEnabled { get; set; }

    /// <summary>
    /// Instructions for the AI to generate personalized comments.
    /// Example: "Generate a professional and technical comment. Mention something specific from the content."
    /// </summary>
    public string? AiCommentInstructions { get; set; }

    // AI Share with Comment generation settings
    /// <summary>
    /// Enable AI-generated thoughts when sharing posts instead of using templates.
    /// </summary>
    public bool AiShareWithCommentEnabled { get; set; }

    /// <summary>
    /// Instructions for the AI to generate personalized thoughts when sharing a post.
    /// Example: "Share your perspective on this post, highlighting how it relates to industry trends."
    /// </summary>
    public string? AiShareWithCommentInstructions { get; set; }

    // Comment templates - each template can be used for comments or share with thoughts
    public List<string> CommentTemplates { get; set; } = [];

    // Share with thoughts templates
    public List<string> ShareWithCommentTemplates { get; set; } = [];

    // Foreign key to Configuration (one-to-one)
    public Guid ConfigurationId { get; set; }

    // Navigation property
    public Configuration Configuration { get; set; } = null!;

    /// <summary>
    /// Collection of action filters for this configuration.
    /// Each filter defines criteria for executing specific actions.
    /// </summary>
    public List<ActionFilter> ActionFilters { get; set; } = [];
}
