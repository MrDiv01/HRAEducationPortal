using HRAEducationPortal.Data;
using Microsoft.EntityFrameworkCore;

namespace HRAEducationPortal.Helpers;

public static class StudentWeekAccessHelper
{
    public static async Task<HashSet<Guid>> GetGrantedWeekPlanIdsForClassAsync(
        ApplicationDbContext db,
        Guid studentId,
        Guid classId)
    {
        var ids = await (
            from access in db.StudentWeekPlanAccess
            join week in db.WeekPlans on access.WeekPlanId equals week.Id
            where access.StudentId == studentId && week.ClassId == classId
            select access.WeekPlanId).ToListAsync();

        return ids.ToHashSet();
    }

    public static async Task<bool> HasWeekPlanAccessAsync(
        ApplicationDbContext db,
        Guid studentId,
        Guid weekPlanId) =>
        await db.StudentWeekPlanAccess
            .AnyAsync(a => a.StudentId == studentId && a.WeekPlanId == weekPlanId);

    public static async Task<bool> HasDayModuleAccessAsync(
        ApplicationDbContext db,
        Guid studentId,
        Guid dayModuleId)
    {
        var weekPlanId = await db.DayModules
            .Where(d => d.Id == dayModuleId)
            .Select(d => (Guid?)d.WeekPlanId)
            .FirstOrDefaultAsync();

        return weekPlanId is not null
            && await HasWeekPlanAccessAsync(db, studentId, weekPlanId.Value);
    }

    public static async Task<bool> HasAssignmentAccessAsync(
        ApplicationDbContext db,
        Guid studentId,
        Guid assignmentId)
    {
        var weekPlanId = await db.Assignments
            .Where(a => a.Id == assignmentId)
            .Select(a => (Guid?)a.WeekPlanId)
            .FirstOrDefaultAsync();

        return weekPlanId is not null
            && await HasWeekPlanAccessAsync(db, studentId, weekPlanId.Value);
    }
}
