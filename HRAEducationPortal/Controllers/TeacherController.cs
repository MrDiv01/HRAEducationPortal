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

[Authorize(Roles = "Teacher")]
public class TeacherController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly IWebHostEnvironment _environment;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public TeacherController(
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

    public IActionResult Dashboard() => RedirectToAction(nameof(MyClasses));

    public async Task<IActionResult> MyClasses()
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        ViewBag.ActiveNav = "classes";
        ViewBag.Classes = await GetMyClassesAsync(user.Id);
        return View();
    }

    public async Task<IActionResult> ClassDetails(Guid id)
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        var classRoom = await GetTeacherClassAsync(user.Id, id);
        if (classRoom is null) return NotFound();

        ViewBag.ActiveNav = "classes";
        ViewBag.ClassRoom = classRoom;
        await LoadClassDetailsDataAsync(user.Id, id);
        return View();
    }

    public IActionResult CreateManage()
    {
        ViewBag.ActiveNav = "manage";
        return View();
    }

    public async Task<IActionResult> Grading()
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        ViewBag.ActiveNav = "grading";
        var classes = await GetMyClassesAsync(user.Id);
        var submissions = await GetTeacherSubmissionsAsync(user.Id);
        ViewBag.OverallAverage = CalculateAverageScore(submissions);
        ViewBag.ClassSummaries = BuildClassGradeSummaries(classes, submissions);
        return View();
    }

    public async Task<IActionResult> GroupGrading(Guid id)
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        var classRoom = await GetTeacherClassAsync(user.Id, id);
        if (classRoom is null) return NotFound();

        ViewBag.ActiveNav = "grading";
        ViewBag.ClassRoom = classRoom;
        var submissions = (await GetTeacherSubmissionsAsync(user.Id))
            .Where(s => s.ClassId == id)
            .ToList();
        ViewBag.ClassAverage = CalculateAverageScore(submissions);
        ViewBag.StudentSummaries = BuildStudentGradeSummaries(submissions);
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> CreateWeek()
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        ViewBag.ActiveNav = "manage";
        ViewBag.Classes = await GetMyClassesAsync(user.Id);
        return View(new CreateWeekViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> CreateWeek(CreateWeekViewModel model)
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        ViewBag.ActiveNav = "manage";
        ViewBag.Classes = await GetMyClassesAsync(user.Id);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (await GetTeacherClassAsync(user.Id, model.ClassId) is null)
        {
            return NotFound();
        }

        _db.WeekPlans.Add(new WeekPlan
        {
            ClassId = model.ClassId,
            TeacherId = user.Id,
            Name = model.WeekName
        });
        await _db.SaveChangesAsync();

        TempData["Message"] = _localizer["Msg_WeekCreated"].Value;
        return RedirectToClassDetails(model.ClassId);
    }

    [HttpGet]
    public async Task<IActionResult> CreateDayModule()
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        ViewBag.ActiveNav = "manage";
        var myClassIds = await GetMyClassIdsAsync(user.Id);
        ViewBag.Weeks = await _db.WeekPlans
            .Where(x => myClassIds.Contains(x.ClassId))
            .Include(w => w.ClassRoom)
            .ToListAsync();
        return View(new CreateDayModuleViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> CreateDayModule(CreateDayModuleViewModel model)
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        var myClassIds = await GetMyClassIdsAsync(user.Id);
        ViewBag.ActiveNav = "manage";
        ViewBag.Weeks = await _db.WeekPlans
            .Where(x => myClassIds.Contains(x.ClassId))
            .Include(w => w.ClassRoom)
            .ToListAsync();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (model.ModulePdfFile is null || model.ModulePdfFile.Length == 0)
        {
            ModelState.AddModelError(nameof(model.ModulePdfFile), "PDF fayli secilmelidir.");
            return View(model);
        }

        if (!model.ModulePdfFile.ContentType.Contains("pdf", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(model.ModulePdfFile), "Yalniz PDF qebul edilir.");
            return View(model);
        }

        var week = await _db.WeekPlans.FirstOrDefaultAsync(w => w.Id == model.WeekId && myClassIds.Contains(w.ClassId));
        if (week is null)
        {
            ModelState.AddModelError(string.Empty, "Hefte tapilmadi.");
            return View(model);
        }

        var normalizedVideoUrl = VideoEmbedHelper.NormalizeYouTubeEmbedUrl(model.YouTubeEmbedLink);
        if (!string.IsNullOrWhiteSpace(model.YouTubeEmbedLink) && normalizedVideoUrl is null)
        {
            ModelState.AddModelError(
                nameof(model.YouTubeEmbedLink),
                "YouTube linki ve ya iframe kodu duzgun deyil. watch?v=, youtu.be ve ya embed linki istifade edin.");
            return View(model);
        }

        var modulePdfPath = await SaveModulePdfAsync(model.ModulePdfFile);
        var module = new DayModule
        {
            WeekPlanId = week.Id,
            Name = model.DayName,
            ModulePdfPath = modulePdfPath,
            YouTubeEmbedLink = normalizedVideoUrl ?? string.Empty
        };
        _db.DayModules.Add(module);
        await _db.SaveChangesAsync();

        TempData["Message"] = _localizer["Msg_DayCreated"].Value;
        return RedirectToClassDetails(week.ClassId, module.Id);
    }

    [HttpGet]
    public async Task<IActionResult> EditDayModule(Guid id)
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        var module = await GetDayModuleForTeacherAsync(id, user.Id);
        if (module is null) return NotFound();

        ViewBag.ActiveNav = "classes";
        return View(new EditDayModuleViewModel
        {
            Id = module.Id,
            ClassId = module.WeekPlan?.ClassId ?? Guid.Empty,
            WeekId = module.WeekPlanId,
            DayName = module.Name,
            YouTubeEmbedLink = module.YouTubeEmbedLink,
            CurrentModulePdfPath = module.ModulePdfPath
        });
    }

    [HttpPost]
    public async Task<IActionResult> EditDayModule(EditDayModuleViewModel model)
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        var module = await GetDayModuleForTeacherAsync(model.Id, user.Id);
        if (module is null) return NotFound();

        var classId = module.WeekPlan?.ClassId ?? model.ClassId;

        if (!ModelState.IsValid)
        {
            model.CurrentModulePdfPath = module.ModulePdfPath;
            model.ClassId = classId;
            ViewBag.ActiveNav = "classes";
            return View(model);
        }

        if (model.ModulePdfFile is { Length: > 0 })
        {
            if (!model.ModulePdfFile.ContentType.Contains("pdf", StringComparison.OrdinalIgnoreCase)
                && !model.ModulePdfFile.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(nameof(model.ModulePdfFile), "Yalniz PDF qebul edilir.");
                model.CurrentModulePdfPath = module.ModulePdfPath;
                model.ClassId = classId;
                ViewBag.ActiveNav = "classes";
                return View(model);
            }

            var oldPath = module.ModulePdfPath;
            module.ModulePdfPath = await SaveModulePdfAsync(model.ModulePdfFile);
            TryDeleteModulePdf(oldPath);
        }

        var normalizedVideoUrl = VideoEmbedHelper.NormalizeYouTubeEmbedUrl(model.YouTubeEmbedLink);
        if (!string.IsNullOrWhiteSpace(model.YouTubeEmbedLink) && normalizedVideoUrl is null)
        {
            ModelState.AddModelError(
                nameof(model.YouTubeEmbedLink),
                "YouTube linki ve ya iframe kodu duzgun deyil. watch?v=, youtu.be ve ya embed linki istifade edin.");
            model.CurrentModulePdfPath = module.ModulePdfPath;
            model.ClassId = classId;
            ViewBag.ActiveNav = "classes";
            return View(model);
        }

        module.Name = model.DayName;
        module.YouTubeEmbedLink = normalizedVideoUrl ?? string.Empty;
        await _db.SaveChangesAsync();

        TempData["Message"] = _localizer["Msg_DayUpdated"].Value;
        return RedirectToClassDetails(classId, module.Id);
    }

    [HttpGet]
    public async Task<IActionResult> EnableTaskSlot()
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        ViewBag.ActiveNav = "manage";
        var myClassIds = await GetMyClassIdsAsync(user.Id);
        ViewBag.Weeks = await _db.WeekPlans
            .Where(w => myClassIds.Contains(w.ClassId))
            .Include(w => w.DayModules)
            .Include(w => w.ClassRoom)
            .ToListAsync();
        return View(new EnableTaskSlotViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> EnableTaskSlot(EnableTaskSlotViewModel model)
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        var myClassIds = await GetMyClassIdsAsync(user.Id);
        ViewBag.ActiveNav = "manage";
        ViewBag.Weeks = await _db.WeekPlans
            .Where(w => myClassIds.Contains(w.ClassId))
            .Include(w => w.DayModules)
            .Include(w => w.ClassRoom)
            .ToListAsync();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var week = await _db.WeekPlans
            .Include(w => w.DayModules)
            .FirstOrDefaultAsync(w => w.Id == model.WeekId && myClassIds.Contains(w.ClassId));
        if (week is null)
        {
            ModelState.AddModelError(string.Empty, "Hefte tapilmadi.");
            return View(model);
        }

        var module = week.DayModules.FirstOrDefault(d => d.Id == model.DayModuleId);
        if (module is null)
        {
            ModelState.AddModelError(string.Empty, "Day module tapilmadi.");
            return View(model);
        }

        if (model.HasDeadline && !model.DeadlineAt.HasValue)
        {
            ModelState.AddModelError(nameof(model.DeadlineAt), _localizer["Msg_DeadlineRequired"].Value);
            return View(model);
        }

        module.TaskSubmissionEnabled = true;
        module.TaskDeadlineUtc = TaskDeadlineHelper.ToDeadlineUtc(model.HasDeadline, model.DeadlineAt);
        await _db.SaveChangesAsync();
        TempData["Message"] = _localizer["Msg_TaskSlotEnabled"].Value;
        return RedirectToClassDetails(week.ClassId, model.DayModuleId);
    }

    [HttpPost]
    public async Task<IActionResult> GradeSubmission(GradeSubmissionViewModel model)
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        if (!ModelState.IsValid)
        {
            TempData["Error"] = _localizer["Msg_GradeInvalid"].Value;
            return await RedirectAfterGradeAsync(user.Id, model.SubmissionId);
        }

        var submission = await _db.StudentTaskSubmissions
            .Include(s => s.Grade)
            .Include(s => s.ClassRoom)
            .FirstOrDefaultAsync(s => s.Id == model.SubmissionId);

        if (submission is null)
        {
            TempData["Error"] = _localizer["Msg_SubmissionNotFound"].Value;
            return RedirectToAction(nameof(Grading));
        }
        if (submission.ClassRoom?.TeacherId != user.Id)
        {
            TempData["Error"] = _localizer["Msg_NoSubmissionPermission"].Value;
            return RedirectToAction(nameof(Grading));
        }

        if (submission.Grade is null)
        {
            _db.Grades.Add(new Grade
            {
                StudentTaskSubmissionId = submission.Id,
                Score = model.Score,
                Feedback = model.Feedback
            });
        }
        else
        {
            submission.Grade.Score = model.Score;
            submission.Grade.Feedback = model.Feedback;
            submission.Grade.GradedAtUtc = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        TempData["Message"] = _localizer["Msg_GradeSaved"].Value;
        return RedirectToClassDetails(submission.ClassId, submission.DayModuleId);
    }

    private async Task<IActionResult> RedirectAfterGradeAsync(Guid teacherId, Guid submissionId)
    {
        var submission = await _db.StudentTaskSubmissions
            .FirstOrDefaultAsync(s => s.Id == submissionId && s.ClassRoom!.TeacherId == teacherId);
        if (submission is null)
        {
            return RedirectToAction(nameof(Grading));
        }

        return RedirectToClassDetails(submission.ClassId, submission.DayModuleId);
    }

    private async Task<AppUser?> GetCurrentTeacherAsync() =>
        await _userManager.GetUserAsync(User);

    private async Task<HashSet<Guid>> GetMyClassIdsAsync(Guid teacherId) =>
        (await _db.ClassRooms.Where(c => c.TeacherId == teacherId).Select(c => c.Id).ToListAsync()).ToHashSet();

    private async Task<List<ClassRoom>> GetMyClassesAsync(Guid teacherId) =>
        await _db.ClassRooms
            .Where(c => c.TeacherId == teacherId)
            .OrderBy(c => c.Name)
            .ToListAsync();

    private async Task<ClassRoom?> GetTeacherClassAsync(Guid teacherId, Guid classId) =>
        await _db.ClassRooms.FirstOrDefaultAsync(c => c.Id == classId && c.TeacherId == teacherId);

    private async Task<List<StudentTaskSubmission>> GetTeacherSubmissionsAsync(Guid teacherId)
    {
        var myClassIds = await GetMyClassIdsAsync(teacherId);
        return await _db.StudentTaskSubmissions
            .Where(s => myClassIds.Contains(s.ClassId))
            .Include(s => s.Student)
            .Include(s => s.DayModule)
            .Include(s => s.ClassRoom)
            .Include(s => s.Files)
            .Include(s => s.Grade)
            .OrderByDescending(s => s.SubmittedAtUtc)
            .ToListAsync();
    }

    private async Task LoadClassDetailsDataAsync(Guid teacherId, Guid classId)
    {
        var weeks = await _db.WeekPlans
            .Where(w => w.ClassId == classId)
            .Include(w => w.DayModules)
            .OrderBy(w => w.Name)
            .ToListAsync();

        var submissions = await _db.StudentTaskSubmissions
            .Where(s => s.ClassId == classId)
            .Include(s => s.Student)
            .Include(s => s.Files)
            .Include(s => s.Grade)
            .OrderByDescending(s => s.SubmittedAtUtc)
            .ToListAsync();

        ViewBag.Weeks = weeks;
        ViewBag.ClassId = classId;
        ViewBag.SubmissionsByDay = submissions
            .GroupBy(s => s.DayModuleId)
            .ToDictionary(g => g.Key, g => g.ToList());
    }

    private static double? CalculateAverageScore(IEnumerable<StudentTaskSubmission> submissions)
    {
        var graded = submissions.Where(s => s.Grade is not null).ToList();
        return graded.Count == 0 ? null : Math.Round(graded.Average(s => s.Grade!.Score), 1);
    }

    private static List<StudentGroupGradeSummary> BuildClassGradeSummaries(
        List<ClassRoom> classes,
        List<StudentTaskSubmission> submissions)
    {
        return classes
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

    private static List<TeacherStudentGradeSummary> BuildStudentGradeSummaries(
        List<StudentTaskSubmission> submissions)
    {
        return submissions
            .GroupBy(s => s.StudentId)
            .Select(g =>
            {
                var studentSubs = g.ToList();
                var graded = studentSubs.Where(s => s.Grade is not null).ToList();
                return new TeacherStudentGradeSummary
                {
                    StudentId = g.Key,
                    StudentName = studentSubs.First().Student?.FullName ?? "—",
                    AverageScore = graded.Count == 0 ? null : Math.Round(graded.Average(s => s.Grade!.Score), 1),
                    GradedCount = graded.Count,
                    PendingCount = studentSubs.Count - graded.Count
                };
            })
            .OrderBy(s => s.StudentName)
            .ToList();
    }

    private async Task<DayModule?> GetDayModuleForTeacherAsync(Guid dayModuleId, Guid teacherId)
    {
        var myClassIds = await GetMyClassIdsAsync(teacherId);
        return await _db.DayModules
            .Include(d => d.WeekPlan)
            .FirstOrDefaultAsync(d =>
                d.Id == dayModuleId &&
                d.WeekPlan != null &&
                myClassIds.Contains(d.WeekPlan.ClassId));
    }

    private async Task<string> SaveModulePdfAsync(IFormFile pdfFile)
    {
        var uploadsDir = Path.Combine(_environment.WebRootPath, "uploads", "modules");
        Directory.CreateDirectory(uploadsDir);
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(pdfFile.FileName)}";
        var filePath = Path.Combine(uploadsDir, fileName);
        await using (var stream = System.IO.File.Create(filePath))
        {
            await pdfFile.CopyToAsync(stream);
        }

        return $"/uploads/modules/{fileName}";
    }

    private void TryDeleteModulePdf(string? webPath)
    {
        if (string.IsNullOrWhiteSpace(webPath) || !webPath.StartsWith("/uploads/modules/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var relative = webPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var physical = Path.Combine(_environment.WebRootPath, relative);
        if (System.IO.File.Exists(physical))
        {
            System.IO.File.Delete(physical);
        }
    }

    private IActionResult RedirectToClassDetails(Guid classId, Guid? dayModuleId = null)
    {
        var url = Url.Action(nameof(ClassDetails), new { id = classId }) ?? $"/Teacher/ClassDetails/{classId}";
        if (dayModuleId.HasValue)
        {
            url += $"#day-{dayModuleId.Value}";
        }

        return Redirect(url);
    }
}
