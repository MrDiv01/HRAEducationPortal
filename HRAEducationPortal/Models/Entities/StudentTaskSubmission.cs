namespace HRAEducationPortal.Models;

public sealed class StudentTaskSubmission
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudentId { get; set; }
    public AppUser? Student { get; set; }
    public Guid ClassId { get; set; }
    public ClassRoom? ClassRoom { get; set; }
    public Guid WeekId { get; set; }
    public WeekPlan? WeekPlan { get; set; }
    public Guid DayModuleId { get; set; }
    public DayModule? DayModule { get; set; }
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<SubmissionFile> Files { get; set; } = new List<SubmissionFile>();
    public Grade? Grade { get; set; }
}
