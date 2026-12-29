using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace HRAEducationPortal.Models;

public sealed class LoginViewModel
{
    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public sealed class CreateUserViewModel
{
    [Required]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    [MinLength(6)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string Email { get; set; } = string.Empty;
}

public sealed class EditUserViewModel
{
    public Guid Id { get; set; }

    [Required]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [MinLength(6)]
    public string? NewPassword { get; set; }
}

public sealed class CreateWeekViewModel
{
    [Required]
    public Guid ClassId { get; set; }

    [Required]
    public string WeekName { get; set; } = string.Empty;
}

public sealed class CreateDayModuleViewModel
{
    [Required]
    public Guid WeekId { get; set; }

    [Required]
    public string DayName { get; set; } = string.Empty;

    [Required]
    public IFormFile? ModulePdfFile { get; set; }

    public string YouTubeEmbedLink { get; set; } = string.Empty;
}

public sealed class EditDayModuleViewModel
{
    public Guid Id { get; set; }

    public Guid ClassId { get; set; }

    public Guid WeekId { get; set; }

    [Required]
    public string DayName { get; set; } = string.Empty;

    public IFormFile? ModulePdfFile { get; set; }

    public string YouTubeEmbedLink { get; set; } = string.Empty;

    public string CurrentModulePdfPath { get; set; } = string.Empty;
}

public sealed class EnableTaskSlotViewModel
{
    [Required]
    public Guid WeekId { get; set; }

    [Required]
    public Guid DayModuleId { get; set; }

    public bool HasDeadline { get; set; }

    public DateTime? DeadlineAt { get; set; }
}

public sealed class AssignStudentViewModel
{
    [Required]
    public Guid StudentId { get; set; }

    [Required]
    public Guid ClassId { get; set; }
}

public sealed class ManageStudentWeekAccessViewModel
{
    public Guid ClassId { get; set; }
    public Guid StudentId { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public List<WeekPlanAccessItemViewModel> Weeks { get; set; } = [];
    public List<Guid> SelectedWeekPlanIds { get; set; } = [];
}

public sealed class WeekPlanAccessItemViewModel
{
    public Guid WeekPlanId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int DayModuleCount { get; set; }
    public bool IsGranted { get; set; }
}

public sealed class CreateClassViewModel
{
    [Required]
    public string ClassName { get; set; } = string.Empty;

    [Required]
    public Guid TeacherId { get; set; }
}

public sealed class EditClassViewModel
{
    public Guid Id { get; set; }

    [Required]
    public string ClassName { get; set; } = string.Empty;

    [Required]
    public Guid TeacherId { get; set; }
}

public sealed class SubmitTaskViewModel
{
    [Required]
    public Guid ClassId { get; set; }

    [Required]
    public Guid WeekId { get; set; }

    [Required]
    public Guid DayModuleId { get; set; }

    [Required]
    public List<IFormFile> PdfFiles { get; set; } = [];
}

public sealed class StudentWatchedVideoItem
{
    public Guid DayModuleId { get; set; }
    public Guid ClassId { get; set; }
    public string DayName { get; set; } = string.Empty;
    public string ClassName { get; set; } = string.Empty;
    public string? VideoEmbedUrl { get; set; }
    public string? ThumbnailUrl { get; set; }
    public DateTime WatchedAtUtc { get; set; }
}

public sealed class StudentGroupGradeSummary
{
    public Guid ClassId { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public double? AverageScore { get; set; }
    public int GradedCount { get; set; }
    public int PendingCount { get; set; }
}

public sealed class TeacherStudentGradeSummary
{
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public double? AverageScore { get; set; }
    public int GradedCount { get; set; }
    public int PendingCount { get; set; }
}

public sealed class GradeSubmissionViewModel
{
    [Required]
    public Guid SubmissionId { get; set; }

    [Range(0, 100)]
    public int Score { get; set; }

    public string? Feedback { get; set; }
}

public sealed class CreateAssignmentViewModel
{
    [Required]
    [MaxLength(160)]
    public string Header { get; set; } = string.Empty;

    [Required]
    [MaxLength(4000)]
    public string Description { get; set; } = string.Empty;

    public IFormFile? PdfFile { get; set; }

    public string? YouTubeEmbedLink { get; set; }

    public bool HasDeadline { get; set; }

    public DateTime? DeadlineAt { get; set; }
}

public sealed class AttachAssignmentViewModel
{
    [Required]
    public Guid WeekId { get; set; }
}

public sealed class PendingAssignmentDraft
{
    public string Header { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? PdfPath { get; set; }
    public string? YouTubeEmbedLink { get; set; }
    public DateTime? DeadlineUtc { get; set; }
}

public sealed class EditAssignmentViewModel
{
    public Guid Id { get; set; }

    public Guid ClassId { get; set; }

    public Guid WeekId { get; set; }

    [Required]
    [MaxLength(160)]
    public string Header { get; set; } = string.Empty;

    [Required]
    [MaxLength(4000)]
    public string Description { get; set; } = string.Empty;

    public IFormFile? PdfFile { get; set; }

    public string? YouTubeEmbedLink { get; set; }

    public string? CurrentPdfPath { get; set; }

    public bool RemovePdf { get; set; }

    public bool HasDeadline { get; set; }

    public DateTime? DeadlineAt { get; set; }
}

public sealed class SubmitAssignmentTaskViewModel
{
    [Required]
    public Guid ClassId { get; set; }

    [Required]
    public Guid WeekId { get; set; }

    [Required]
    public Guid AssignmentId { get; set; }

    [Required]
    public List<IFormFile> PdfFiles { get; set; } = [];
}

public sealed class GradeListItem
{
    public Guid ClassId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int? Score { get; set; }
    public string? Feedback { get; set; }
    public DateTime SubmittedAtUtc { get; set; }
    public bool IsLate { get; set; }
}
