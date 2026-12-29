using System.ComponentModel.DataAnnotations;

namespace HRAEducationPortal.Models;

public sealed class Grade
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudentTaskSubmissionId { get; set; }
    public StudentTaskSubmission? StudentTaskSubmission { get; set; }

    [Range(0, 100)]
    public int Score { get; set; }

    public string? Feedback { get; set; }
    public DateTime GradedAtUtc { get; set; } = DateTime.UtcNow;
}
