using System.ComponentModel.DataAnnotations;

namespace JobSearch.Data.Models;

public enum FormFieldType
{
    Select,
    Text,
    Radio,
    Checkbox,
    TextArea,
    Autocomplete,
    Unknown
}

public enum FormQuestionStatus
{
    Pending,        // Question discovered, waiting for user to provide answer
    Answered,       // User provided an answer
    Skipped,        // User decided to skip this question
    AnswerInvalid   // Answer provided but LinkedIn validation failed
}

public enum FormQuestionScope
{
    Unset,          // Not yet assigned - user needs to decide scope
    Provider,       // Answer applies to all configurations for this provider (e.g., email, phone)
    Configuration   // Answer is specific to a particular configuration
}

public class FormQuestion
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(500)]
    public string QuestionText { get; set; } = string.Empty;

    [Required]
    [MaxLength(64)]
    public string QuestionHash { get; set; } = string.Empty;

    public FormFieldType FieldType { get; set; } = FormFieldType.Unknown;

    /// <summary>
    /// Whether this field is required to submit the form
    /// </summary>
    public bool IsRequired { get; set; } = true;

    /// <summary>
    /// JSON array of options for select/radio fields. E.g., ["Yes", "No"]
    /// </summary>
    public string? Options { get; set; }

    public DateTime FirstSeenAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// User-provided answer for this question (applies globally)
    /// </summary>
    [MaxLength(2000)]
    public string? Answer { get; set; }

    /// <summary>
    /// Status of the question: Pending, Answered, or Skipped
    /// </summary>
    public FormQuestionStatus Status { get; set; } = FormQuestionStatus.Pending;

    /// <summary>
    /// Scope of the question: Unset (default), Provider (global), or Configuration (specific)
    /// </summary>
    public FormQuestionScope Scope { get; set; } = FormQuestionScope.Unset;

    /// <summary>
    /// LinkedIn validation error message when the answer doesn't match the expected format
    /// </summary>
    [MaxLength(500)]
    public string? ValidationError { get; set; }

    /// <summary>
    /// The provider this question belongs to (when Scope is Provider)
    /// </summary>
    public Guid? ProviderId { get; set; }

    /// <summary>
    /// The specific configuration this question belongs to (when Scope is Configuration)
    /// </summary>
    public Guid? ConfigurationId { get; set; }

    // Navigation properties
    public Provider? Provider { get; set; }
    public Configuration? Configuration { get; set; }
    public ICollection<AppliedJobQuestion> AppliedJobQuestions { get; set; } = [];

    public static string ComputeQuestionHash(string questionText)
    {
        var normalized = questionText.Trim().ToLowerInvariant();
        var bytes = System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
