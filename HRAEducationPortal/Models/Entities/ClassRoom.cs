using System.ComponentModel.DataAnnotations;

namespace HRAEducationPortal.Models;

public sealed class ClassRoom
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    public Guid TeacherId { get; set; }
    public AppUser? Teacher { get; set; }
    public ICollection<ClassEnrollment> Enrollments { get; set; } = new List<ClassEnrollment>();
    public ICollection<WeekPlan> WeekPlans { get; set; } = new List<WeekPlan>();
}
