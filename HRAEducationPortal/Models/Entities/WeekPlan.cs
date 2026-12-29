using System.ComponentModel.DataAnnotations;

namespace HRAEducationPortal.Models;

public sealed class WeekPlan
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClassId { get; set; }
    public ClassRoom? ClassRoom { get; set; }
    public Guid TeacherId { get; set; }
    public AppUser? Teacher { get; set; }

    [Required]
    [MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    public ICollection<DayModule> DayModules { get; set; } = new List<DayModule>();
    public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
}
