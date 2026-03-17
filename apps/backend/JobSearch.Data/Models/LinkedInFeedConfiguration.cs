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

    // AI Filtering settings
    /// <summary>
    /// Enable AI-based filtering to evaluate post relevance beyond keyword matching.
    /// </summary>
    public bool AiFilteringEnabled { get; set; }

    /// <summary>
    /// Instructions for the AI to evaluate if a post is relevant.
    /// Example: "Evaluate if this post genuinely discusses blockchain development, smart contracts or DeFi."
    /// </summary>
    public string? AiFilteringInstructions { get; set; }

    /// <summary>
    /// Minimum relevance percentage (0-100) required to process the post.
    /// Example: 65 means posts with 65% or higher relevance will be processed.
    /// </summary>
    public int AiFilteringThreshold { get; set; } = 70;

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

    // Comment templates - each template can be used for comments or share with thoughts
    public List<string> CommentTemplates { get; set; } = [];

    // Share with thoughts templates
    public List<string> ShareWithCommentTemplates { get; set; } = [];

    // Foreign key to Configuration (one-to-one)
    public Guid ConfigurationId { get; set; }

    // Navigation property
    public Configuration Configuration { get; set; } = null!;
}
