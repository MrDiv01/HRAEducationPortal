using System.ComponentModel.DataAnnotations;

namespace HRAEducationPortal.Models;

public sealed class AssignmentGrade
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AssignmentTaskSubmissionId { get; set; }
    public AssignmentTaskSubmission? AssignmentTaskSubmission { get; set; }

    [Range(0, 100)]
    public int Score { get; set; }

    public string? Feedback { get; set; }
    public DateTime GradedAtUtc { get; set; } = DateTime.UtcNow;
}
