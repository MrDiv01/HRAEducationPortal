namespace HRAEducationPortal.Models;

public sealed class AssignmentTaskSubmission
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudentId { get; set; }
    public AppUser? Student { get; set; }
    public Guid ClassId { get; set; }
    public ClassRoom? ClassRoom { get; set; }
    public Guid WeekId { get; set; }
    public WeekPlan? WeekPlan { get; set; }
    public Guid AssignmentId { get; set; }
    public Assignment? Assignment { get; set; }
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<AssignmentSubmissionFile> Files { get; set; } = new List<AssignmentSubmissionFile>();
    public AssignmentGrade? Grade { get; set; }
}
