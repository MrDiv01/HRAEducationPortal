using System.ComponentModel.DataAnnotations;

namespace HRAEducationPortal.Models;

public sealed class DayModule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WeekPlanId { get; set; }
    public WeekPlan? WeekPlan { get; set; }

    [Required]
    [MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string ModulePdfPath { get; set; } = string.Empty;

    [Required]
    public string YouTubeEmbedLink { get; set; } = string.Empty;

    public bool TaskSubmissionEnabled { get; set; }

    /// <summary>Null = no deadline; set when task has a due date.</summary>
    public DateTime? TaskDeadlineUtc { get; set; }

    public ICollection<StudentTaskSubmission> TaskSubmissions { get; set; } = new List<StudentTaskSubmission>();
}
