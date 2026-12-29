using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRAEducationPortal.Controllers;

[Authorize]
public class PortalController : Controller
{
    public IActionResult Index()
    {
        if (User.IsInRole("Admin")) return RedirectToAction("Dashboard", "Admin");
        if (User.IsInRole("Teacher")) return RedirectToAction("MyClasses", "Teacher");
        return RedirectToAction("MyGroups", "Student");
    }
}
