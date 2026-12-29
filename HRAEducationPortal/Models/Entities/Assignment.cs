using System.ComponentModel.DataAnnotations;

namespace HRAEducationPortal.Models;

public sealed class Assignment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WeekPlanId { get; set; }
    public WeekPlan? WeekPlan { get; set; }

    [Required]
    [MaxLength(160)]
    public string Header { get; set; } = string.Empty;

    [Required]
    [MaxLength(4000)]
    public string Description { get; set; } = string.Empty;

    public string? PdfPath { get; set; }

    public string? YouTubeEmbedLink { get; set; }

    /// <summary>Null = no deadline; set when the assignment has a due date and time.</summary>
    public DateTime? DeadlineUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<AssignmentTaskSubmission> TaskSubmissions { get; set; } = new List<AssignmentTaskSubmission>();
}
