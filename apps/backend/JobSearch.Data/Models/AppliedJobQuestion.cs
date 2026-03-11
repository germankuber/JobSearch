namespace JobSearch.Data.Models;

/// <summary>
/// Join table linking AppliedJob to FormQuestion - tracks which questions were asked for each job application
/// </summary>
public class AppliedJobQuestion
{
    public Guid Id { get; set; }

    public Guid AppliedJobId { get; set; }
    public AppliedJob AppliedJob { get; set; } = null!;

    public Guid FormQuestionId { get; set; }
    public FormQuestion FormQuestion { get; set; } = null!;

    /// <summary>
    /// The answer given for this specific job application (may override the global answer)
    /// </summary>
    public string? AnswerGiven { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
