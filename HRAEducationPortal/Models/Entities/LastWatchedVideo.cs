namespace HRAEducationPortal.Models;

public sealed class LastWatchedVideo
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StudentId { get; set; }
    public AppUser? Student { get; set; }
    public Guid DayModuleId { get; set; }
    public DayModule? DayModule { get; set; }
    public DateTime WatchedAtUtc { get; set; } = DateTime.UtcNow;
}
