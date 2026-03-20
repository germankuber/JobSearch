using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobSearch.Data.Models;

public class TwitterActionFilter
{
    [Key]
    public Guid Id { get; set; }

    public Guid TwitterFeedConfigurationId { get; set; }

    [ForeignKey(nameof(TwitterFeedConfigurationId))]
    public TwitterFeedConfiguration TwitterFeedConfiguration { get; set; } = null!;

    public TwitterActionFilterType ActionType { get; set; }
    public FilterType FilterType { get; set; }
    public bool Enabled { get; set; }
    public string? Instructions { get; set; }
    public int Threshold { get; set; } = 70;
    public int? MinValue { get; set; }
}

public enum TwitterActionFilterType
{
    General,
    Like,
    Reply,
    Retweet,
    QuoteTweet
}
