namespace JobSearch.Data.Models;

public enum JobApplicationProcessStatus
{
    Running,
    Completed,
    Error
}

public class JobApplicationProcess
{
    public Guid Id { get; set; }

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    public DateTime? FinishedAt { get; set; }

    public JobApplicationProcessStatus Status { get; set; } = JobApplicationProcessStatus.Running;

    // Foreign key to Configuration
    public Guid ConfigurationId { get; set; }

    // Navigation properties
    public Configuration Configuration { get; set; } = null!;
    public ICollection<AppliedJob> AppliedJobs { get; set; } = [];
}
