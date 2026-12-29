using HRAEducationPortal.Data;
using HRAEducationPortal.Helpers;
using HRAEducationPortal.Models;
using HRAEducationPortal.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using System.Text.Json;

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
        var assignmentSubmissions = await GetTeacherAssignmentSubmissionsAsync(user.Id);
        ViewBag.OverallAverage = CalculateCombinedAverage(submissions, assignmentSubmissions);
        ViewBag.ClassSummaries = BuildClassGradeSummaries(classes, submissions, assignmentSubmissions);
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
        var assignmentSubmissions = (await GetTeacherAssignmentSubmissionsAsync(user.Id))
            .Where(s => s.ClassId == id)
            .ToList();
        ViewBag.ClassAverage = CalculateCombinedAverage(submissions, assignmentSubmissions);
        ViewBag.StudentSummaries = BuildStudentGradeSummaries(submissions, assignmentSubmissions);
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

    [HttpPost]
    public async Task<IActionResult> DeleteDayModule(Guid id)
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        var module = await GetDayModuleForTeacherAsync(id, user.Id);
        if (module is null)
        {
            TempData["Error"] = _localizer["Msg_DayModuleNotFound"].Value;
            return RedirectToAction(nameof(MyClasses));
        }

        var classId = module.WeekPlan?.ClassId ?? Guid.Empty;
        var weekId = module.WeekPlanId;
        await DeleteDayModuleRelatedDataAsync(module);
        await _db.SaveChangesAsync();

        TempData["Message"] = _localizer["Msg_DayDeleted"].Value;
        if (classId == Guid.Empty)
        {
            return RedirectToAction(nameof(MyClasses));
        }

        var url = Url.Action(nameof(ClassDetails), new { id = classId }) ?? $"/Teacher/ClassDetails/{classId}";
        return Redirect($"{url}#week-{weekId}");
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

    [HttpGet]
    public async Task<IActionResult> CreateAssignment()
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        ViewBag.ActiveNav = "manage";
        return View(new CreateAssignmentViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> CreateAssignment(CreateAssignmentViewModel model)
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        ViewBag.ActiveNav = "manage";

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (model.HasDeadline && !model.DeadlineAt.HasValue)
        {
            ModelState.AddModelError(nameof(model.DeadlineAt), _localizer["Msg_DeadlineRequired"].Value);
            return View(model);
        }

        string? pdfPath = null;
        if (model.PdfFile is { Length: > 0 })
        {
            if (!IsPdfFile(model.PdfFile))
            {
                ModelState.AddModelError(nameof(model.PdfFile), _localizer["Msg_PdfOnly"].Value);
                return View(model);
            }

            pdfPath = await SaveAssignmentPdfAsync(model.PdfFile);
        }

        var normalizedVideoUrl = VideoEmbedHelper.NormalizeYouTubeEmbedUrl(model.YouTubeEmbedLink);
        if (!string.IsNullOrWhiteSpace(model.YouTubeEmbedLink) && normalizedVideoUrl is null)
        {
            ModelState.AddModelError(
                nameof(model.YouTubeEmbedLink),
                "YouTube linki ve ya iframe kodu duzgun deyil. watch?v=, youtu.be ve ya embed linki istifade edin.");
            return View(model);
        }

        var draft = new PendingAssignmentDraft
        {
            Header = model.Header.Trim(),
            Description = model.Description.Trim(),
            PdfPath = pdfPath,
            YouTubeEmbedLink = normalizedVideoUrl,
            DeadlineUtc = TaskDeadlineHelper.ToDeadlineUtc(model.HasDeadline, model.DeadlineAt)
        };
        TempData["PendingAssignmentDraft"] = JsonSerializer.Serialize(draft);
        return RedirectToAction(nameof(SelectAssignmentTerm));
    }

    [HttpGet]
    public async Task<IActionResult> SelectAssignmentTerm()
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        var draft = ReadPendingAssignmentDraft();
        if (draft is null)
        {
            TempData["Error"] = _localizer["Msg_AssignmentDraftMissing"].Value;
            return RedirectToAction(nameof(CreateAssignment));
        }

        ViewBag.ActiveNav = "manage";
        ViewBag.Draft = draft;
        ViewBag.Weeks = await GetTeacherWeeksAsync(user.Id);
        TempData.Keep("PendingAssignmentDraft");
        return View(new AttachAssignmentViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> AttachAssignment(AttachAssignmentViewModel model)
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        var draft = ReadPendingAssignmentDraft();
        if (draft is null)
        {
            TempData["Error"] = _localizer["Msg_AssignmentDraftMissing"].Value;
            return RedirectToAction(nameof(CreateAssignment));
        }

        var myClassIds = await GetMyClassIdsAsync(user.Id);
        ViewBag.ActiveNav = "manage";
        ViewBag.Draft = draft;
        ViewBag.Weeks = await GetTeacherWeeksAsync(user.Id);

        if (!ModelState.IsValid)
        {
            TempData.Keep("PendingAssignmentDraft");
            return View("SelectAssignmentTerm", model);
        }

        var week = await _db.WeekPlans.FirstOrDefaultAsync(w => w.Id == model.WeekId && myClassIds.Contains(w.ClassId));
        if (week is null)
        {
            ModelState.AddModelError(nameof(model.WeekId), _localizer["Msg_TermNotFound"].Value);
            TempData.Keep("PendingAssignmentDraft");
            return View("SelectAssignmentTerm", model);
        }

        var assignment = new Assignment
        {
            WeekPlanId = week.Id,
            Header = draft.Header,
            Description = draft.Description,
            PdfPath = draft.PdfPath,
            YouTubeEmbedLink = draft.YouTubeEmbedLink,
            DeadlineUtc = draft.DeadlineUtc
        };
        _db.Assignments.Add(assignment);
        await _db.SaveChangesAsync();
        TempData.Remove("PendingAssignmentDraft");

        TempData["Message"] = _localizer["Msg_AssignmentCreated"].Value;
        return RedirectToClassDetails(week.ClassId, assignmentId: assignment.Id);
    }

    [HttpGet]
    public async Task<IActionResult> EditAssignment(Guid id)
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        var assignment = await GetAssignmentForTeacherAsync(id, user.Id);
        if (assignment is null) return NotFound();

        ViewBag.ActiveNav = "classes";
        return View(new EditAssignmentViewModel
        {
            Id = assignment.Id,
            ClassId = assignment.WeekPlan?.ClassId ?? Guid.Empty,
            WeekId = assignment.WeekPlanId,
            Header = assignment.Header,
            Description = assignment.Description,
            YouTubeEmbedLink = assignment.YouTubeEmbedLink,
            CurrentPdfPath = assignment.PdfPath,
            HasDeadline = assignment.DeadlineUtc.HasValue,
            DeadlineAt = assignment.DeadlineUtc?.ToLocalTime()
        });
    }

    [HttpPost]
    public async Task<IActionResult> EditAssignment(EditAssignmentViewModel model)
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        var assignment = await GetAssignmentForTeacherAsync(model.Id, user.Id);
        if (assignment is null) return NotFound();

        var classId = assignment.WeekPlan?.ClassId ?? model.ClassId;
        ViewBag.ActiveNav = "classes";

        if (!ModelState.IsValid)
        {
            model.CurrentPdfPath = assignment.PdfPath;
            model.ClassId = classId;
            return View(model);
        }

        if (model.HasDeadline && !model.DeadlineAt.HasValue)
        {
            ModelState.AddModelError(nameof(model.DeadlineAt), _localizer["Msg_DeadlineRequired"].Value);
            model.CurrentPdfPath = assignment.PdfPath;
            model.ClassId = classId;
            return View(model);
        }

        if (model.PdfFile is { Length: > 0 })
        {
            if (!IsPdfFile(model.PdfFile))
            {
                ModelState.AddModelError(nameof(model.PdfFile), _localizer["Msg_PdfOnly"].Value);
                model.CurrentPdfPath = assignment.PdfPath;
                model.ClassId = classId;
                return View(model);
            }

            var oldPath = assignment.PdfPath;
            assignment.PdfPath = await SaveAssignmentPdfAsync(model.PdfFile);
            TryDeleteAssignmentPdf(oldPath);
        }
        else if (model.RemovePdf)
        {
            TryDeleteAssignmentPdf(assignment.PdfPath);
            assignment.PdfPath = null;
        }

        var normalizedVideoUrl = VideoEmbedHelper.NormalizeYouTubeEmbedUrl(model.YouTubeEmbedLink);
        if (!string.IsNullOrWhiteSpace(model.YouTubeEmbedLink) && normalizedVideoUrl is null)
        {
            ModelState.AddModelError(
                nameof(model.YouTubeEmbedLink),
                "YouTube linki ve ya iframe kodu duzgun deyil. watch?v=, youtu.be ve ya embed linki istifade edin.");
            model.CurrentPdfPath = assignment.PdfPath;
            model.ClassId = classId;
            return View(model);
        }

        assignment.Header = model.Header.Trim();
        assignment.Description = model.Description.Trim();
        assignment.YouTubeEmbedLink = normalizedVideoUrl;
        assignment.DeadlineUtc = TaskDeadlineHelper.ToDeadlineUtc(model.HasDeadline, model.DeadlineAt);
        await _db.SaveChangesAsync();

        TempData["Message"] = _localizer["Msg_AssignmentUpdated"].Value;
        return RedirectToClassDetails(classId, assignmentId: assignment.Id);
    }

    [HttpPost]
    public async Task<IActionResult> GradeAssignmentSubmission(GradeSubmissionViewModel model)
    {
        var user = await GetCurrentTeacherAsync();
        if (user is null) return RedirectToAction("Login", "Account");

        if (!ModelState.IsValid)
        {
            TempData["Error"] = _localizer["Msg_GradeInvalid"].Value;
            return await RedirectAfterAssignmentGradeAsync(user.Id, model.SubmissionId);
        }

        var submission = await _db.AssignmentTaskSubmissions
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
            _db.AssignmentGrades.Add(new AssignmentGrade
            {
                AssignmentTaskSubmissionId = submission.Id,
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
        return RedirectToClassDetails(submission.ClassId, assignmentId: submission.AssignmentId);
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

    private async Task<IActionResult> RedirectAfterAssignmentGradeAsync(Guid teacherId, Guid submissionId)
    {
        var submission = await _db.AssignmentTaskSubmissions
            .FirstOrDefaultAsync(s => s.Id == submissionId && s.ClassRoom!.TeacherId == teacherId);
        if (submission is null)
        {
            return RedirectToAction(nameof(Grading));
        }

        return RedirectToClassDetails(submission.ClassId, assignmentId: submission.AssignmentId);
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
            .Include(w => w.Assignments)
            .OrderBy(w => w.Name)
            .ToListAsync();

        var submissions = await _db.StudentTaskSubmissions
            .Where(s => s.ClassId == classId)
            .Include(s => s.Student)
            .Include(s => s.Files)
            .Include(s => s.Grade)
            .OrderByDescending(s => s.SubmittedAtUtc)
            .ToListAsync();

        var assignmentSubmissions = await _db.AssignmentTaskSubmissions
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
        ViewBag.SubmissionsByAssignment = assignmentSubmissions
            .GroupBy(s => s.AssignmentId)
            .ToDictionary(g => g.Key, g => g.ToList());
    }

    private async Task<List<AssignmentTaskSubmission>> GetTeacherAssignmentSubmissionsAsync(Guid teacherId)
    {
        var myClassIds = await GetMyClassIdsAsync(teacherId);
        return await _db.AssignmentTaskSubmissions
            .Where(s => myClassIds.Contains(s.ClassId))
            .Include(s => s.Student)
            .Include(s => s.Assignment)
            .Include(s => s.ClassRoom)
            .Include(s => s.Files)
            .Include(s => s.Grade)
            .OrderByDescending(s => s.SubmittedAtUtc)
            .ToListAsync();
    }

    private static double? CalculateCombinedAverage(
        IEnumerable<StudentTaskSubmission> submissions,
        IEnumerable<AssignmentTaskSubmission> assignmentSubmissions)
    {
        var scores = submissions.Where(s => s.Grade is not null).Select(s => s.Grade!.Score)
            .Concat(assignmentSubmissions.Where(s => s.Grade is not null).Select(s => s.Grade!.Score))
            .ToList();
        return scores.Count == 0 ? null : Math.Round(scores.Average(), 1);
    }

    private static List<StudentGroupGradeSummary> BuildClassGradeSummaries(
        List<ClassRoom> classes,
        List<StudentTaskSubmission> submissions,
        List<AssignmentTaskSubmission> assignmentSubmissions)
    {
        return classes
            .Select(c =>
            {
                var classSubs = submissions.Where(s => s.ClassId == c.Id).ToList();
                var classAssignmentSubs = assignmentSubmissions.Where(s => s.ClassId == c.Id).ToList();
                var gradedCount = classSubs.Count(s => s.Grade is not null) + classAssignmentSubs.Count(s => s.Grade is not null);
                var totalCount = classSubs.Count + classAssignmentSubs.Count;
                return new StudentGroupGradeSummary
                {
                    ClassId = c.Id,
                    ClassName = c.Name,
                    AverageScore = CalculateCombinedAverage(classSubs, classAssignmentSubs),
                    GradedCount = gradedCount,
                    PendingCount = totalCount - gradedCount
                };
            })
            .ToList();
    }

    private static List<TeacherStudentGradeSummary> BuildStudentGradeSummaries(
        List<StudentTaskSubmission> submissions,
        List<AssignmentTaskSubmission> assignmentSubmissions)
    {
        var studentIds = submissions.Select(s => s.StudentId)
            .Concat(assignmentSubmissions.Select(s => s.StudentId))
            .Distinct();

        return studentIds
            .Select(studentId =>
            {
                var studentSubs = submissions.Where(s => s.StudentId == studentId).ToList();
                var studentAssignmentSubs = assignmentSubmissions.Where(s => s.StudentId == studentId).ToList();
                var gradedCount = studentSubs.Count(s => s.Grade is not null) + studentAssignmentSubs.Count(s => s.Grade is not null);
                var totalCount = studentSubs.Count + studentAssignmentSubs.Count;
                var studentName = studentSubs.FirstOrDefault()?.Student?.FullName
                    ?? studentAssignmentSubs.FirstOrDefault()?.Student?.FullName
                    ?? "—";
                return new TeacherStudentGradeSummary
                {
                    StudentId = studentId,
                    StudentName = studentName,
                    AverageScore = CalculateCombinedAverage(studentSubs, studentAssignmentSubs),
                    GradedCount = gradedCount,
                    PendingCount = totalCount - gradedCount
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

    private async Task DeleteDayModuleRelatedDataAsync(DayModule module)
    {
        var submissions = await _db.StudentTaskSubmissions
            .Where(s => s.DayModuleId == module.Id)
            .Include(s => s.Files)
            .Include(s => s.Grade)
            .ToListAsync();

        foreach (var submission in submissions)
        {
            if (submission.Grade is not null)
            {
                _db.Grades.Remove(submission.Grade);
            }

            foreach (var file in submission.Files)
            {
                TryDeleteUploadedFile(file.FilePath, "/uploads/tasks/");
            }

            _db.SubmissionFiles.RemoveRange(submission.Files);
            TryDeleteDirectory(Path.Combine(_environment.WebRootPath, "uploads", "tasks", submission.Id.ToString()));
        }

        _db.StudentTaskSubmissions.RemoveRange(submissions);
        _db.LastWatchedVideos.RemoveRange(_db.LastWatchedVideos.Where(x => x.DayModuleId == module.Id));
        TryDeleteModulePdf(module.ModulePdfPath);
        _db.DayModules.Remove(module);
    }

    private void TryDeleteUploadedFile(string? webPath, string allowedPrefix)
    {
        if (string.IsNullOrWhiteSpace(webPath) || !webPath.StartsWith(allowedPrefix, StringComparison.OrdinalIgnoreCase))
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

    private static void TryDeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }

    private async Task<List<WeekPlan>> GetTeacherWeeksAsync(Guid teacherId)
    {
        var myClassIds = await GetMyClassIdsAsync(teacherId);
        return await _db.WeekPlans
            .Where(w => myClassIds.Contains(w.ClassId))
            .Include(w => w.ClassRoom)
            .OrderBy(w => w.ClassRoom!.Name)
            .ThenBy(w => w.Name)
            .ToListAsync();
    }

    private async Task<Assignment?> GetAssignmentForTeacherAsync(Guid assignmentId, Guid teacherId)
    {
        var myClassIds = await GetMyClassIdsAsync(teacherId);
        return await _db.Assignments
            .Include(a => a.WeekPlan)
            .FirstOrDefaultAsync(a =>
                a.Id == assignmentId &&
                a.WeekPlan != null &&
                myClassIds.Contains(a.WeekPlan.ClassId));
    }

    private PendingAssignmentDraft? ReadPendingAssignmentDraft()
    {
        if (TempData["PendingAssignmentDraft"] is not string json || string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<PendingAssignmentDraft>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool IsPdfFile(IFormFile file) =>
        file.ContentType.Contains("pdf", StringComparison.OrdinalIgnoreCase)
        || file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);

    private async Task<string> SaveAssignmentPdfAsync(IFormFile pdfFile)
    {
        var uploadsDir = Path.Combine(_environment.WebRootPath, "uploads", "assignments");
        Directory.CreateDirectory(uploadsDir);
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(pdfFile.FileName)}";
        var filePath = Path.Combine(uploadsDir, fileName);
        await using (var stream = System.IO.File.Create(filePath))
        {
            await pdfFile.CopyToAsync(stream);
        }

        return $"/uploads/assignments/{fileName}";
    }

    private void TryDeleteAssignmentPdf(string? webPath)
    {
        if (string.IsNullOrWhiteSpace(webPath) || !webPath.StartsWith("/uploads/assignments/", StringComparison.OrdinalIgnoreCase))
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

    private IActionResult RedirectToClassDetails(Guid classId, Guid? dayModuleId = null, Guid? assignmentId = null)
    {
        var url = Url.Action(nameof(ClassDetails), new { id = classId }) ?? $"/Teacher/ClassDetails/{classId}";
        if (assignmentId.HasValue)
        {
            url += $"#assignment-{assignmentId.Value}";
        }
        else if (dayModuleId.HasValue)
        {
            url += $"#day-{dayModuleId.Value}";
        }

        return Redirect(url);
    }
}
