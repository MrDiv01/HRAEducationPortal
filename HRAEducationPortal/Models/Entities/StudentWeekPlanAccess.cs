namespace HRAEducationPortal.Models;

public sealed class StudentWeekPlanAccess
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudentId { get; set; }
    public AppUser? Student { get; set; }
    public Guid WeekPlanId { get; set; }
    public WeekPlan? WeekPlan { get; set; }
    public DateTime GrantedAtUtc { get; set; } = DateTime.UtcNow;
}
