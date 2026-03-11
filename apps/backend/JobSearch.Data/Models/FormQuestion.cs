using System.ComponentModel.DataAnnotations;

namespace JobSearch.Data.Models;

public enum FormFieldType
{
    Select,
    Text,
    Radio,
    Checkbox,
    TextArea,
    Unknown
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
    /// JSON array of options for select/radio fields. E.g., ["Yes", "No"]
    /// </summary>
    [MaxLength(2000)]
    public string? Options { get; set; }

    public DateTime FirstSeenAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// User-provided answer for this question (applies globally)
    /// </summary>
    [MaxLength(500)]
    public string? Answer { get; set; }

    // Navigation property
    public ICollection<AppliedJobQuestion> AppliedJobQuestions { get; set; } = [];

    public static string ComputeQuestionHash(string questionText)
    {
        var normalized = questionText.Trim().ToLowerInvariant();
        var bytes = System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
