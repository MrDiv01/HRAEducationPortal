using HRAEducationPortal.Models;

namespace HRAEducationPortal.Helpers;

public static class TaskDeadlineHelper
{
    public static bool HasDeadline(DayModule day) => day.TaskDeadlineUtc.HasValue;

    public static bool IsLateSubmission(DayModule day, DateTime submittedAtUtc) =>
        day.TaskDeadlineUtc.HasValue && submittedAtUtc > day.TaskDeadlineUtc.Value;

    public static DateTime? ToDeadlineUtc(bool hasDeadline, DateTime? deadlineLocal)
    {
        if (!hasDeadline || !deadlineLocal.HasValue)
        {
            return null;
        }

        var local = deadlineLocal.Value;
        if (local.Kind == DateTimeKind.Utc)
        {
            return local;
        }

        if (local.Kind == DateTimeKind.Unspecified)
        {
            local = DateTime.SpecifyKind(local, DateTimeKind.Local);
        }

        return local.ToUniversalTime();
    }

    public static string FormatDeadlineLocal(DateTime deadlineUtc) =>
        deadlineUtc.ToLocalTime().ToString("g");
}
