using HRAEducationPortal.Data;
using HRAEducationPortal.Helpers;
using HRAEducationPortal.Models;
using HRAEducationPortal.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace HRAEducationPortal.Controllers;

[Authorize(Roles = "Student")]
public class StudentController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly IWebHostEnvironment _environment;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public StudentController(
        ApplicationDbContext db,
        UserManager<AppUser> userManager,
        IWebHostEnvironment environment,
        IStringLocalizer<SharedResource> localizer)
    {
        _db = db;
        _userManager = userManager;
        _environment = environment;
        _localizer = localizer;
    }

    public IActionResult Dashboard() => RedirectToAction(nameof(MyGroups));

    public async Task<IActionResult> MyGroups()
    {
        var user = await GetCurrentStudentAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        ViewBag.ActiveNav = "groups";
        ViewBag.Classes = await GetStudentClassesAsync(user.Id);
        return View();
    }

    public async Task<IActionResult> GroupLessons(Guid id)
    {
        var user = await GetCurrentStudentAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        var classRoom = await GetStudentClassAsync(user.Id, id);
        if (classRoom is null) return NotFound();

        ViewBag.ActiveNav = "groups";
        ViewBag.ClassRoom = classRoom;
        await LoadGroupLessonsDataAsync(user.Id, id);
        return View();
    }

    public async Task<IActionResult> Progress()
    {
        var user = await GetCurrentStudentAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        ViewBag.ActiveNav = "progress";
        var submissions = await GetStudentSubmissionsAsync(user.Id);
        var graded = submissions.Count(s => s.Grade is not null);
        ViewBag.ProgressPercent = submissions.Count == 0 ? 0 : (int)Math.Round((graded / (double)submissions.Count) * 100);
        ViewBag.MySubmissions = submissions;
        return View();
    }

    public async Task<IActionResult> LastWatched()
    {
        var user = await GetCurrentStudentAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        ViewBag.ActiveNav = "watched";
        var watched = await _db.LastWatchedVideos
            .Where(x => x.StudentId == user.Id)
            .Include(x => x.DayModule)
                .ThenInclude(d => d!.WeekPlan)
                .ThenInclude(w => w!.ClassRoom)
            .OrderByDescending(x => x.WatchedAtUtc)
            .ToListAsync();

        var items = watched.Select(w =>
        {
            var module = w.DayModule;
            var classRoom = module?.WeekPlan?.ClassRoom;
            return new StudentWatchedVideoItem
            {
                DayModuleId = w.DayModuleId,
                ClassId = module?.WeekPlan?.ClassId ?? Guid.Empty,
                DayName = module?.Name ?? string.Empty,
                ClassName = classRoom?.Name ?? string.Empty,
                VideoEmbedUrl = VideoEmbedHelper.NormalizeYouTubeEmbedUrl(module?.YouTubeEmbedLink),
                ThumbnailUrl = VideoEmbedHelper.GetYouTubeThumbnailUrl(module?.YouTubeEmbedLink),
                WatchedAtUtc = w.WatchedAtUtc
            };
        }).Where(x => x.ClassId != Guid.Empty).ToList();

        var filtered = new List<StudentWatchedVideoItem>();
        foreach (var item in items)
        {
            if (await StudentWeekAccessHelper.HasDayModuleAccessAsync(_db, user.Id, item.DayModuleId))
            {
                filtered.Add(item);
            }
        }

        return View(filtered);
    }

    public async Task<IActionResult> Grades()
    {
        var user = await GetCurrentStudentAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        ViewBag.ActiveNav = "grades";
        var classes = await GetStudentClassesAsync(user.Id);
        var submissions = await GetStudentSubmissionsAsync(user.Id);
        ViewBag.OverallAverage = CalculateAverageScore(submissions);
        ViewBag.OverallGradedCount = submissions.Count(s => s.Grade is not null);
        ViewBag.GroupSummaries = BuildGroupGradeSummaries(classes, submissions);
        return View();
    }

    public async Task<IActionResult> GroupGrades(Guid id)
    {
        var user = await GetCurrentStudentAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        var classRoom = await GetStudentClassAsync(user.Id, id);
        if (classRoom is null) return NotFound();

        ViewBag.ActiveNav = "grades";
        ViewBag.ClassRoom = classRoom;
        var submissions = (await GetStudentSubmissionsAsync(user.Id))
            .Where(s => s.ClassId == id)
            .ToList();
        ViewBag.GroupAverage = CalculateAverageScore(submissions);
        ViewBag.MySubmissions = submissions;
        return View();
    }

    [HttpGet]
    public IActionResult SubmitTask() => RedirectToAction(nameof(MyGroups));

    [HttpPost]
    public async Task<IActionResult> SubmitTask(SubmitTaskViewModel model)
    {
        var user = await GetCurrentStudentAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        var classIds = await GetStudentClassIdsAsync(user.Id);

        IActionResult RedirectWithError(string message)
        {
            TempData["Error"] = message;
            return RedirectToGroupLessons(model.ClassId, model.DayModuleId);
        }

        if (!ModelState.IsValid)
        {
            var first = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage;
            return RedirectWithError(first ?? _localizer["Msg_InvalidData"].Value);
        }

        if (!classIds.Contains(model.ClassId))
        {
            return RedirectWithError(_localizer["Msg_ClassNotYours"].Value);
        }

        var week = await _db.WeekPlans.FirstOrDefaultAsync(w => w.Id == model.WeekId && w.ClassId == model.ClassId);
        var module = await _db.DayModules.FirstOrDefaultAsync(d => d.Id == model.DayModuleId && d.WeekPlanId == model.WeekId);

        if (week is null || module is null || !module.TaskSubmissionEnabled)
        {
            return RedirectWithError(_localizer["Msg_TaskSlotNotFound"].Value);
        }

        if (!await StudentWeekAccessHelper.HasWeekPlanAccessAsync(_db, user.Id, model.WeekId))
        {
            return RedirectWithError(_localizer["Msg_LessonAccessDenied"].Value);
        }

        if (model.PdfFiles.Count == 0)
        {
            return RedirectWithError(_localizer["Msg_AtLeastOnePdf"].Value);
        }
        var validPdfFiles = model.PdfFiles
            .Where(f => f.Length > 0 && f.ContentType.Contains("pdf", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (validPdfFiles.Count == 0)
        {
            return RedirectWithError(_localizer["Msg_PdfOnly"].Value);
        }

        var submission = new StudentTaskSubmission
        {
            StudentId = user.Id,
            ClassId = model.ClassId,
            WeekId = model.WeekId,
            DayModuleId = model.DayModuleId
        };
        _db.StudentTaskSubmissions.Add(submission);
        await _db.SaveChangesAsync();

        var uploadsDir = Path.Combine(_environment.WebRootPath, "uploads", "tasks", submission.Id.ToString());
        Directory.CreateDirectory(uploadsDir);

        foreach (var file in validPdfFiles)
        {
            var storedName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
            var targetPath = Path.Combine(uploadsDir, storedName);
            await using var stream = System.IO.File.Create(targetPath);
            await file.CopyToAsync(stream);

            _db.SubmissionFiles.Add(new SubmissionFile
            {
                StudentTaskSubmissionId = submission.Id,
                FileName = file.FileName,
                FilePath = $"/uploads/tasks/{submission.Id}/{storedName}"
            });
        }

        await _db.SaveChangesAsync();

        TempData["Message"] = _localizer["Msg_TaskUploaded"].Value;
        return RedirectToGroupLessons(model.ClassId, model.DayModuleId);
    }

    [HttpPost]
    public async Task<IActionResult> MarkVideoWatched(Guid dayModuleId, Guid? classId)
    {
        var user = await GetCurrentStudentAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        if (!classId.HasValue)
        {
            classId = await _db.DayModules
                .Where(d => d.Id == dayModuleId)
                .Select(d => d.WeekPlan!.ClassId)
                .FirstOrDefaultAsync();
        }

        if (classId is null || !await IsStudentInClassAsync(user.Id, classId.Value))
        {
            return NotFound();
        }

        if (!await StudentWeekAccessHelper.HasDayModuleAccessAsync(_db, user.Id, dayModuleId))
        {
            return NotFound();
        }

        var existing = await _db.LastWatchedVideos.FirstOrDefaultAsync(x => x.StudentId == user.Id && x.DayModuleId == dayModuleId);

        if (existing is null)
        {
            _db.LastWatchedVideos.Add(new LastWatchedVideo
            {
                StudentId = user.Id,
                DayModuleId = dayModuleId
            });
        }
        else
        {
            existing.WatchedAtUtc = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();

        return RedirectToGroupLessons(classId.Value, dayModuleId);
    }

    private async Task<AppUser?> GetCurrentStudentAsync() =>
        await _userManager.GetUserAsync(User);

    private async Task<List<Guid>> GetStudentClassIdsAsync(Guid studentId) =>
        await _db.ClassEnrollments.Where(c => c.StudentId == studentId).Select(c => c.ClassRoomId).ToListAsync();

    private async Task<bool> IsStudentInClassAsync(Guid studentId, Guid classId) =>
        await _db.ClassEnrollments.AnyAsync(e => e.StudentId == studentId && e.ClassRoomId == classId);

    private async Task<ClassRoom?> GetStudentClassAsync(Guid studentId, Guid classId) =>
        await _db.ClassEnrollments
            .Where(e => e.StudentId == studentId && e.ClassRoomId == classId)
            .Select(e => e.ClassRoom)
            .FirstOrDefaultAsync();

    private async Task<List<ClassRoom>> GetStudentClassesAsync(Guid studentId) =>
        await _db.ClassEnrollments
            .Where(e => e.StudentId == studentId)
            .Select(e => e.ClassRoom!)
            .ToListAsync();

    private async Task<List<StudentTaskSubmission>> GetStudentSubmissionsAsync(Guid studentId) =>
        await _db.StudentTaskSubmissions
            .Where(s => s.StudentId == studentId)
            .Include(s => s.DayModule)
            .Include(s => s.Files)
            .Include(s => s.Grade)
            .OrderByDescending(s => s.SubmittedAtUtc)
            .ToListAsync();

    private async Task LoadGroupLessonsDataAsync(Guid studentId, Guid classId)
    {
        var grantedWeekIds = await StudentWeekAccessHelper.GetGrantedWeekPlanIdsForClassAsync(_db, studentId, classId);

        var weeks = await _db.WeekPlans
            .Where(w => w.ClassId == classId && grantedWeekIds.Contains(w.Id))
            .Include(w => w.DayModules)
            .OrderBy(w => w.Name)
            .ToListAsync();

        var mySubmissions = await _db.StudentTaskSubmissions
            .Where(s => s.StudentId == studentId && s.ClassId == classId)
            .Include(s => s.Files)
            .Include(s => s.Grade)
            .OrderByDescending(s => s.SubmittedAtUtc)
            .ToListAsync();

        var watchedIds = await _db.LastWatchedVideos
            .Where(x => x.StudentId == studentId)
            .Select(x => x.DayModuleId)
            .ToListAsync();

        ViewBag.Weeks = weeks;
        ViewBag.ClassId = classId;
        ViewBag.WatchedDayIds = watchedIds.ToHashSet();
        ViewBag.LatestSubmissionByDay = mySubmissions
            .GroupBy(s => s.DayModuleId)
            .ToDictionary(g => g.Key, g => g.First());
        ViewBag.HasWeekPlansInClass = await _db.WeekPlans.AnyAsync(w => w.ClassId == classId);
    }

    private static double? CalculateAverageScore(IEnumerable<StudentTaskSubmission> submissions)
    {
        var graded = submissions.Where(s => s.Grade is not null).ToList();
        return graded.Count == 0 ? null : Math.Round(graded.Average(s => s.Grade!.Score), 1);
    }

    private static List<StudentGroupGradeSummary> BuildGroupGradeSummaries(
        List<ClassRoom> classes,
        List<StudentTaskSubmission> submissions)
    {
        return classes
            .OrderBy(c => c.Name)
            .Select(c =>
            {
                var classSubs = submissions.Where(s => s.ClassId == c.Id).ToList();
                var graded = classSubs.Where(s => s.Grade is not null).ToList();
                return new StudentGroupGradeSummary
                {
                    ClassId = c.Id,
                    ClassName = c.Name,
                    AverageScore = graded.Count == 0 ? null : Math.Round(graded.Average(s => s.Grade!.Score), 1),
                    GradedCount = graded.Count,
                    PendingCount = classSubs.Count - graded.Count
                };
            })
            .ToList();
    }

    private IActionResult RedirectToGroupLessons(Guid classId, Guid? dayModuleId = null)
    {
        var url = Url.Action(nameof(GroupLessons), new { id = classId }) ?? $"/Student/GroupLessons/{classId}";
        if (dayModuleId.HasValue)
        {
            url += $"#day-{dayModuleId.Value}";
        }

        return Redirect(url);
    }
}
