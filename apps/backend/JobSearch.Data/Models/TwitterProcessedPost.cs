using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;

namespace JobSearch.Data.Models;

public class TwitterProcessedPost
{
    [Key]
    public Guid Id { get; set; }

    // Tweet identification
    [Required]
    public string TweetId { get; set; } = string.Empty;

    [Required]
    public string TweetIdHash { get; set; } = string.Empty;

    public string? TweetTextPreview { get; set; }

    // Action information
    public TwitterFeedActionType ActionType { get; set; }
    public TwitterProcessedPostStatus Status { get; set; }

    // Generated content (for replies, quote tweets)
    public string? GeneratedContent { get; set; }

    // Relationships
    public Guid ProcessId { get; set; }
    public Guid ConfigurationId { get; set; }

    // Metadata
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public static string ComputeTweetIdHash(string tweetId)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(tweetId));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
