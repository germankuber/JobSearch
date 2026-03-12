namespace JobSearch.Data.Models;

public enum ProcessStatus
{
    Running,
    Completed,
    Error
}

public class Process
{
    public Guid Id { get; set; }

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    public DateTime? FinishedAt { get; set; }

    public ProcessStatus Status { get; set; } = ProcessStatus.Running;

    // Foreign key to Configuration
    public Guid ConfigurationId { get; set; }

    // Navigation properties
    public Configuration Configuration { get; set; } = null!;
    public ICollection<AppliedJob> AppliedJobs { get; set; } = [];
    public ICollection<LinkedInProcessedFeedPost> ProcessedFeedPosts { get; set; } = [];
}
