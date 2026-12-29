using HRAEducationPortal.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HRAEducationPortal.Data;

public sealed class ApplicationDbContext : IdentityDbContext<AppUser, Microsoft.AspNetCore.Identity.IdentityRole<Guid>, Guid>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<ClassRoom> ClassRooms => Set<ClassRoom>();
    public DbSet<ClassEnrollment> ClassEnrollments => Set<ClassEnrollment>();
    public DbSet<WeekPlan> WeekPlans => Set<WeekPlan>();
    public DbSet<DayModule> DayModules => Set<DayModule>();
    public DbSet<StudentTaskSubmission> StudentTaskSubmissions => Set<StudentTaskSubmission>();
    public DbSet<SubmissionFile> SubmissionFiles => Set<SubmissionFile>();
    public DbSet<Grade> Grades => Set<Grade>();
    public DbSet<LastWatchedVideo> LastWatchedVideos => Set<LastWatchedVideo>();
    public DbSet<StudentWeekPlanAccess> StudentWeekPlanAccess => Set<StudentWeekPlanAccess>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ClassEnrollment>()
            .HasIndex(x => new { x.ClassRoomId, x.StudentId })
            .IsUnique();

        builder.Entity<ClassRoom>()
            .HasOne(x => x.Teacher)
            .WithMany()
            .HasForeignKey(x => x.TeacherId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<ClassEnrollment>()
            .HasOne(x => x.ClassRoom)
            .WithMany(c => c.Enrollments)
            .HasForeignKey(x => x.ClassRoomId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<ClassEnrollment>()
            .HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<StudentTaskSubmission>()
            .HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<StudentTaskSubmission>()
            .HasOne(x => x.ClassRoom)
            .WithMany()
            .HasForeignKey(x => x.ClassId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<StudentTaskSubmission>()
            .HasOne(x => x.WeekPlan)
            .WithMany()
            .HasForeignKey(x => x.WeekId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<StudentTaskSubmission>()
            .HasOne(x => x.DayModule)
            .WithMany(d => d.TaskSubmissions)
            .HasForeignKey(x => x.DayModuleId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<StudentTaskSubmission>()
            .HasOne(x => x.Grade)
            .WithOne(g => g.StudentTaskSubmission)
            .HasForeignKey<Grade>(g => g.StudentTaskSubmissionId);

        builder.Entity<LastWatchedVideo>()
            .HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<LastWatchedVideo>()
            .HasOne(x => x.DayModule)
            .WithMany()
            .HasForeignKey(x => x.DayModuleId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<StudentWeekPlanAccess>()
            .HasIndex(x => new { x.StudentId, x.WeekPlanId })
            .IsUnique();

        builder.Entity<StudentWeekPlanAccess>()
            .HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<StudentWeekPlanAccess>()
            .HasOne(x => x.WeekPlan)
            .WithMany()
            .HasForeignKey(x => x.WeekPlanId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
