using HRAEducationPortal.Data;
using HRAEducationPortal.Models;
using HRAEducationPortal.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace HRAEducationPortal.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public AdminController(
        ApplicationDbContext db,
        UserManager<AppUser> userManager,
        IStringLocalizer<SharedResource> localizer)
    {
        _db = db;
        _userManager = userManager;
        _localizer = localizer;
    }

    public async Task<IActionResult> Dashboard()
    {
        ViewBag.ActiveNav = "overview";
        ViewBag.TeacherCount = (await _userManager.GetUsersInRoleAsync("Teacher")).Count;
        ViewBag.StudentCount = (await _userManager.GetUsersInRoleAsync("Student")).Count;
        ViewBag.ClassCount = await _db.ClassRooms.CountAsync();
        return View();
    }

    public async Task<IActionResult> Teachers()
    {
        ViewBag.ActiveNav = "teachers";
        return View(await _userManager.GetUsersInRoleAsync("Teacher"));
    }

    public async Task<IActionResult> Students()
    {
        ViewBag.ActiveNav = "students";
        return View(await _userManager.GetUsersInRoleAsync("Student"));
    }

    [HttpGet]
    public IActionResult CreateTeacher()
    {
        ViewBag.ActiveNav = "teachers";
        return View(new CreateUserViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> CreateTeacher(CreateUserViewModel model)
    {
        ViewBag.ActiveNav = "teachers";
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (await _userManager.FindByNameAsync(model.Username) is not null)
        {
            ModelState.AddModelError(nameof(model.Username), _localizer["Msg_UsernameExists"].Value);
            return View(model);
        }

        var user = new AppUser
        {
            FullName = model.FullName,
            UserName = model.Username,
            Email = model.Email,
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, "Teacher");
        TempData["Message"] = _localizer["Msg_TeacherCreated"].Value;
        return RedirectToAction(nameof(Teachers));
    }

    [HttpGet]
    public async Task<IActionResult> EditTeacher(Guid id)
    {
        var user = await GetUserInRoleAsync(id, "Teacher");
        if (user is null) return NotFound();

        ViewBag.ActiveNav = "teachers";
        return View(new EditUserViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Username = user.UserName!,
            Email = user.Email!
        });
    }

    [HttpPost]
    public async Task<IActionResult> EditTeacher(EditUserViewModel model)
    {
        ViewBag.ActiveNav = "teachers";
        var user = await GetUserInRoleAsync(model.Id, "Teacher");
        if (user is null) return NotFound();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var existingByName = await _userManager.FindByNameAsync(model.Username);
        if (existingByName is not null && existingByName.Id != user.Id)
        {
            ModelState.AddModelError(nameof(model.Username), _localizer["Msg_UsernameExists"].Value);
            return View(model);
        }

        user.FullName = model.FullName;
        var updateResult = await UpdateUserProfileAsync(user, model);
        if (updateResult is not null)
        {
            ModelState.AddModelError(string.Empty, updateResult);
            return View(model);
        }

        TempData["Message"] = _localizer["Msg_TeacherUpdated"].Value;
        return RedirectToAction(nameof(Teachers));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteTeacher(Guid id)
    {
        var user = await GetUserInRoleAsync(id, "Teacher");
        if (user is null) return NotFound();

        if (await _db.ClassRooms.AnyAsync(c => c.TeacherId == id) ||
            await _db.WeekPlans.AnyAsync(w => w.TeacherId == id))
        {
            TempData["Error"] = _localizer["Msg_TeacherHasClasses"].Value;
            return RedirectToAction(nameof(Teachers));
        }

        var result = await _userManager.DeleteAsync(user);
        TempData[result.Succeeded ? "Message" : "Error"] = result.Succeeded
            ? _localizer["Msg_TeacherDeleted"].Value
            : string.Join(" ", result.Errors.Select(e => e.Description));
        return RedirectToAction(nameof(Teachers));
    }

    [HttpGet]
    public IActionResult CreateStudent()
    {
        ViewBag.ActiveNav = "students";
        return View(new CreateUserViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> CreateStudent(CreateUserViewModel model)
    {
        ViewBag.ActiveNav = "students";
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (await _userManager.FindByNameAsync(model.Username) is not null)
        {
            ModelState.AddModelError(nameof(model.Username), _localizer["Msg_UsernameExists"].Value);
            return View(model);
        }

        var user = new AppUser
        {
            FullName = model.FullName,
            UserName = model.Username,
            Email = model.Email,
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, "Student");
        TempData["Message"] = _localizer["Msg_StudentCreated"].Value;
        return RedirectToAction(nameof(Students));
    }

    [HttpGet]
    public async Task<IActionResult> EditStudent(Guid id)
    {
        var user = await GetUserInRoleAsync(id, "Student");
        if (user is null) return NotFound();

        ViewBag.ActiveNav = "students";
        return View(new EditUserViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Username = user.UserName!,
            Email = user.Email!
        });
    }

    [HttpPost]
    public async Task<IActionResult> EditStudent(EditUserViewModel model)
    {
        ViewBag.ActiveNav = "students";
        var user = await GetUserInRoleAsync(model.Id, "Student");
        if (user is null) return NotFound();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var existingByName = await _userManager.FindByNameAsync(model.Username);
        if (existingByName is not null && existingByName.Id != user.Id)
        {
            ModelState.AddModelError(nameof(model.Username), _localizer["Msg_UsernameExists"].Value);
            return View(model);
        }

        user.FullName = model.FullName;
        var updateResult = await UpdateUserProfileAsync(user, model);
        if (updateResult is not null)
        {
            ModelState.AddModelError(string.Empty, updateResult);
            return View(model);
        }

        TempData["Message"] = _localizer["Msg_StudentUpdated"].Value;
        return RedirectToAction(nameof(Students));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteStudent(Guid id)
    {
        var user = await GetUserInRoleAsync(id, "Student");
        if (user is null) return NotFound();

        await DeleteStudentRelatedDataAsync(id);
        var result = await _userManager.DeleteAsync(user);
        TempData[result.Succeeded ? "Message" : "Error"] = result.Succeeded
            ? _localizer["Msg_StudentDeleted"].Value
            : string.Join(" ", result.Errors.Select(e => e.Description));
        return RedirectToAction(nameof(Students));
    }

    [HttpGet]
    public async Task<IActionResult> AssignStudent(Guid? classId)
    {
        ViewBag.ActiveNav = "classes";
        ViewBag.Students = await _userManager.GetUsersInRoleAsync("Student");
        ViewBag.Classes = await _db.ClassRooms.ToListAsync();
        var model = new AssignStudentViewModel();
        if (classId.HasValue)
        {
            model.ClassId = classId.Value;
        }

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> AssignStudent(AssignStudentViewModel model)
    {
        ViewBag.ActiveNav = "classes";
        ViewBag.Students = await _userManager.GetUsersInRoleAsync("Student");
        ViewBag.Classes = await _db.ClassRooms.ToListAsync();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var classRoom = await _db.ClassRooms.FirstOrDefaultAsync(x => x.Id == model.ClassId);
        if (classRoom is null)
        {
            ModelState.AddModelError(string.Empty, "Class tapılmadı.");
            return View(model);
        }

        var exists = await _db.ClassEnrollments.AnyAsync(x => x.ClassRoomId == model.ClassId && x.StudentId == model.StudentId);
        if (!exists)
        {
            _db.ClassEnrollments.Add(new ClassEnrollment
            {
                ClassRoomId = model.ClassId,
                StudentId = model.StudentId
            });
            await _db.SaveChangesAsync();
        }

        TempData["Message"] = _localizer["Msg_StudentAssigned"].Value;
        return RedirectToAction(nameof(ClassDetails), new { id = model.ClassId });
    }

    public async Task<IActionResult> ClassDetails(Guid id)
    {
        var classRoom = await _db.ClassRooms
            .Include(c => c.Teacher)
            .Include(c => c.Enrollments)
            .ThenInclude(e => e.Student)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (classRoom is null) return NotFound();

        ViewBag.ActiveNav = "classes";
        return View(classRoom);
    }

    [HttpGet]
    public async Task<IActionResult> ManageStudentWeekAccess(Guid classId, Guid studentId)
    {
        var classRoom = await _db.ClassRooms.FirstOrDefaultAsync(c => c.Id == classId);
        var student = await GetUserInRoleAsync(studentId, "Student");
        var enrolled = await _db.ClassEnrollments
            .AnyAsync(e => e.ClassRoomId == classId && e.StudentId == studentId);

        if (classRoom is null || student is null || !enrolled)
        {
            return NotFound();
        }

        var weeks = await _db.WeekPlans
            .Where(w => w.ClassId == classId)
            .Include(w => w.DayModules)
            .OrderBy(w => w.Name)
            .ToListAsync();

        var weekIdsList = weeks.Select(w => w.Id).ToList();
        var grantedIds = await _db.StudentWeekPlanAccess
            .Where(a => a.StudentId == studentId && weekIdsList.Contains(a.WeekPlanId))
            .Select(a => a.WeekPlanId)
            .ToListAsync();
        var grantedSet = grantedIds.ToHashSet();

        ViewBag.ActiveNav = "classes";
        var model = new ManageStudentWeekAccessViewModel
        {
            ClassId = classId,
            StudentId = studentId,
            ClassName = classRoom.Name,
            StudentName = student.FullName,
            SelectedWeekPlanIds = grantedIds,
            Weeks = weeks.Select(w => new WeekPlanAccessItemViewModel
            {
                WeekPlanId = w.Id,
                Name = w.Name,
                DayModuleCount = w.DayModules.Count,
                IsGranted = grantedSet.Contains(w.Id)
            }).ToList()
        };

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> ManageStudentWeekAccess(ManageStudentWeekAccessViewModel model)
    {
        var classRoom = await _db.ClassRooms.FirstOrDefaultAsync(c => c.Id == model.ClassId);
        var student = await GetUserInRoleAsync(model.StudentId, "Student");
        var enrolled = await _db.ClassEnrollments
            .AnyAsync(e => e.ClassRoomId == model.ClassId && e.StudentId == model.StudentId);

        if (classRoom is null || student is null || !enrolled)
        {
            return NotFound();
        }

        var weekIds = await _db.WeekPlans
            .Where(w => w.ClassId == model.ClassId)
            .Select(w => w.Id)
            .ToListAsync();
        var weekIdSet = weekIds.ToHashSet();
        var selected = (model.SelectedWeekPlanIds ?? []).Where(weekIdSet.Contains).ToHashSet();

        var existing = await _db.StudentWeekPlanAccess
            .Where(a => a.StudentId == model.StudentId && weekIdSet.Contains(a.WeekPlanId))
            .ToListAsync();

        foreach (var row in existing.Where(e => !selected.Contains(e.WeekPlanId)))
        {
            _db.StudentWeekPlanAccess.Remove(row);
        }

        var existingIds = existing.Select(e => e.WeekPlanId).ToHashSet();
        foreach (var weekPlanId in selected.Where(id => !existingIds.Contains(id)))
        {
            _db.StudentWeekPlanAccess.Add(new StudentWeekPlanAccess
            {
                StudentId = model.StudentId,
                WeekPlanId = weekPlanId
            });
        }

        await _db.SaveChangesAsync();
        TempData["Message"] = _localizer["Msg_WeekAccessUpdated"].Value;
        return RedirectToAction(nameof(ClassDetails), new { id = model.ClassId });
    }

    public async Task<IActionResult> Classes()
    {
        ViewBag.ActiveNav = "classes";
        var list = await _db.ClassRooms
            .Include(c => c.Teacher)
            .Include(c => c.Enrollments)
            .OrderBy(c => c.Name)
            .ToListAsync();
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> CreateClass()
    {
        ViewBag.ActiveNav = "classes";
        ViewBag.Teachers = await _userManager.GetUsersInRoleAsync("Teacher");
        return View(new CreateClassViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> CreateClass(CreateClassViewModel model)
    {
        ViewBag.ActiveNav = "classes";
        ViewBag.Teachers = await _userManager.GetUsersInRoleAsync("Teacher");

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _db.ClassRooms.Add(new ClassRoom
        {
            Name = model.ClassName,
            TeacherId = model.TeacherId
        });
        await _db.SaveChangesAsync();

        TempData["Message"] = _localizer["Msg_ClassCreated"].Value;
        return RedirectToAction(nameof(Classes));
    }

    [HttpGet]
    public async Task<IActionResult> EditClass(Guid id)
    {
        var classRoom = await _db.ClassRooms
            .Include(c => c.Enrollments)
            .ThenInclude(e => e.Student)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (classRoom is null) return NotFound();

        ViewBag.ActiveNav = "classes";
        ViewBag.Enrollments = classRoom.Enrollments.ToList();
        ViewBag.Teachers = await _userManager.GetUsersInRoleAsync("Teacher");

        return View(new EditClassViewModel
        {
            Id = classRoom.Id,
            ClassName = classRoom.Name,
            TeacherId = classRoom.TeacherId
        });
    }

    [HttpPost]
    public async Task<IActionResult> EditClass(EditClassViewModel model)
    {
        var classRoom = await _db.ClassRooms.FirstOrDefaultAsync(c => c.Id == model.Id);
        if (classRoom is null) return NotFound();

        ViewBag.ActiveNav = "classes";
        ViewBag.Teachers = await _userManager.GetUsersInRoleAsync("Teacher");

        if (!ModelState.IsValid)
        {
            ViewBag.Enrollments = await _db.ClassEnrollments
                .Where(e => e.ClassRoomId == model.Id)
                .Include(e => e.Student)
                .ToListAsync();
            return View(model);
        }

        classRoom.Name = model.ClassName;
        classRoom.TeacherId = model.TeacherId;

        var weekPlans = await _db.WeekPlans.Where(w => w.ClassId == model.Id).ToListAsync();
        foreach (var week in weekPlans)
        {
            week.TeacherId = model.TeacherId;
        }

        await _db.SaveChangesAsync();
        TempData["Message"] = _localizer["Msg_ClassUpdated"].Value;
        return RedirectToAction(nameof(Classes));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteClass(Guid id)
    {
        var classRoom = await _db.ClassRooms.FirstOrDefaultAsync(c => c.Id == id);
        if (classRoom is null) return NotFound();

        await DeleteClassRelatedDataAsync(id);
        _db.ClassRooms.Remove(classRoom);
        await _db.SaveChangesAsync();

        TempData["Message"] = _localizer["Msg_ClassDeleted"].Value;
        return RedirectToAction(nameof(Classes));
    }

    [HttpPost]
    public async Task<IActionResult> RemoveEnrollment(Guid enrollmentId, Guid classId)
    {
        var enrollment = await _db.ClassEnrollments.FirstOrDefaultAsync(e => e.Id == enrollmentId && e.ClassRoomId == classId);
        if (enrollment is not null)
        {
            var weekIds = await _db.WeekPlans
                .Where(w => w.ClassId == classId)
                .Select(w => w.Id)
                .ToListAsync();
            _db.StudentWeekPlanAccess.RemoveRange(
                _db.StudentWeekPlanAccess.Where(a =>
                    a.StudentId == enrollment.StudentId && weekIds.Contains(a.WeekPlanId)));
            _db.ClassEnrollments.Remove(enrollment);
            await _db.SaveChangesAsync();
            TempData["Message"] = _localizer["Msg_StudentRemoved"].Value;
        }

        return RedirectToAction(nameof(ClassDetails), new { id = classId });
    }

    private async Task DeleteClassRelatedDataAsync(Guid classId)
    {
        var weekIds = await _db.WeekPlans.Where(w => w.ClassId == classId).Select(w => w.Id).ToListAsync();
        var dayModuleIds = await _db.DayModules
            .Where(d => weekIds.Contains(d.WeekPlanId))
            .Select(d => d.Id)
            .ToListAsync();

        var submissions = await _db.StudentTaskSubmissions
            .Where(s => s.ClassId == classId)
            .Include(s => s.Files)
            .Include(s => s.Grade)
            .ToListAsync();

        foreach (var submission in submissions)
        {
            if (submission.Grade is not null)
            {
                _db.Grades.Remove(submission.Grade);
            }
            _db.SubmissionFiles.RemoveRange(submission.Files);
        }
        _db.StudentTaskSubmissions.RemoveRange(submissions);

        var assignmentIds = await _db.Assignments
            .Where(a => weekIds.Contains(a.WeekPlanId))
            .Select(a => a.Id)
            .ToListAsync();
        var assignmentSubmissions = await _db.AssignmentTaskSubmissions
            .Where(s => s.ClassId == classId)
            .Include(s => s.Files)
            .Include(s => s.Grade)
            .ToListAsync();
        foreach (var submission in assignmentSubmissions)
        {
            if (submission.Grade is not null)
            {
                _db.AssignmentGrades.Remove(submission.Grade);
            }
            _db.AssignmentSubmissionFiles.RemoveRange(submission.Files);
        }
        _db.AssignmentTaskSubmissions.RemoveRange(assignmentSubmissions);
        if (assignmentIds.Count > 0)
        {
            _db.Assignments.RemoveRange(_db.Assignments.Where(a => assignmentIds.Contains(a.Id)));
        }

        if (weekIds.Count > 0)
        {
            _db.StudentWeekPlanAccess.RemoveRange(
                _db.StudentWeekPlanAccess.Where(a => weekIds.Contains(a.WeekPlanId)));
        }

        if (dayModuleIds.Count > 0)
        {
            _db.LastWatchedVideos.RemoveRange(
                _db.LastWatchedVideos.Where(x => dayModuleIds.Contains(x.DayModuleId)));
            _db.DayModules.RemoveRange(_db.DayModules.Where(d => dayModuleIds.Contains(d.Id)));
        }

        _db.WeekPlans.RemoveRange(_db.WeekPlans.Where(w => w.ClassId == classId));
        _db.ClassEnrollments.RemoveRange(_db.ClassEnrollments.Where(e => e.ClassRoomId == classId));
        await _db.SaveChangesAsync();
    }

    private async Task<string?> UpdateUserProfileAsync(AppUser user, EditUserViewModel model)
    {
        var nameResult = await _userManager.SetUserNameAsync(user, model.Username);
        if (!nameResult.Succeeded)
        {
            return string.Join(" ", nameResult.Errors.Select(e => e.Description));
        }

        var emailResult = await _userManager.SetEmailAsync(user, model.Email);
        if (!emailResult.Succeeded)
        {
            return string.Join(" ", emailResult.Errors.Select(e => e.Description));
        }

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return string.Join(" ", updateResult.Errors.Select(e => e.Description));
        }

        if (!string.IsNullOrWhiteSpace(model.NewPassword))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var passResult = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);
            if (!passResult.Succeeded)
            {
                return string.Join(" ", passResult.Errors.Select(e => e.Description));
            }
        }

        return null;
    }

    private async Task<AppUser?> GetUserInRoleAsync(Guid id, string role)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null) return null;
        return await _userManager.IsInRoleAsync(user, role) ? user : null;
    }

    private async Task DeleteStudentRelatedDataAsync(Guid studentId)
    {
        var submissions = await _db.StudentTaskSubmissions
            .Where(s => s.StudentId == studentId)
            .Include(s => s.Files)
            .Include(s => s.Grade)
            .ToListAsync();

        foreach (var submission in submissions)
        {
            if (submission.Grade is not null)
            {
                _db.Grades.Remove(submission.Grade);
            }
            _db.SubmissionFiles.RemoveRange(submission.Files);
        }
        _db.StudentTaskSubmissions.RemoveRange(submissions);

        var assignmentSubmissions = await _db.AssignmentTaskSubmissions
            .Where(s => s.StudentId == studentId)
            .Include(s => s.Files)
            .Include(s => s.Grade)
            .ToListAsync();
        foreach (var submission in assignmentSubmissions)
        {
            if (submission.Grade is not null)
            {
                _db.AssignmentGrades.Remove(submission.Grade);
            }
            _db.AssignmentSubmissionFiles.RemoveRange(submission.Files);
        }
        _db.AssignmentTaskSubmissions.RemoveRange(assignmentSubmissions);

        _db.LastWatchedVideos.RemoveRange(_db.LastWatchedVideos.Where(x => x.StudentId == studentId));
        _db.StudentWeekPlanAccess.RemoveRange(_db.StudentWeekPlanAccess.Where(x => x.StudentId == studentId));
        _db.ClassEnrollments.RemoveRange(_db.ClassEnrollments.Where(x => x.StudentId == studentId));
        await _db.SaveChangesAsync();
    }
}
