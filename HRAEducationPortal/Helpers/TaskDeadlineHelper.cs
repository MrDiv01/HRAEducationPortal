using HRAEducationPortal.Models;

namespace HRAEducationPortal.Helpers;

public static class TaskDeadlineHelper
{
    public static bool HasDeadline(DayModule day) => day.TaskDeadlineUtc.HasValue;

    public static bool IsLateSubmission(DayModule day, DateTime submittedAtUtc) =>
        IsLateSubmission(day.TaskDeadlineUtc, submittedAtUtc);

    public static bool IsLateSubmission(Assignment assignment, DateTime submittedAtUtc) =>
        IsLateSubmission(assignment.DeadlineUtc, submittedAtUtc);

    public static bool IsLateSubmission(DateTime? deadlineUtc, DateTime submittedAtUtc) =>
        deadlineUtc.HasValue && submittedAtUtc > deadlineUtc.Value;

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
