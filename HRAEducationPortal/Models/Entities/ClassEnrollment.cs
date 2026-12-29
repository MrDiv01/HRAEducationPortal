namespace HRAEducationPortal.Models;

public sealed class ClassEnrollment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClassRoomId { get; set; }
    public ClassRoom? ClassRoom { get; set; }
    public Guid StudentId { get; set; }
    public AppUser? Student { get; set; }
}
