using System.Security.Claims;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ANQS.COMP019.Web.Controllers;

[Authorize(Policy = "ActiveUser")]
public class HomeController(
    IUserShellService userShellService,
    TimeProvider timeProvider,
    IAnnouncementService announcementService) : Controller
{
    private UserShell _shell = new();

#if DEBUG
    private const string RoleCookie = "koku_role";
#endif

    public override async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        UserRole? previewRole = null;

#if DEBUG
        // DEV ONLY: optional ?role=Admin|Officer|Student preview switcher on localhost Debug builds.
        if (IsLocalHost())
        {
            if (TryParseRole(Request.Query["role"].ToString(), out var requested))
            {
                Response.Cookies.Append(RoleCookie, requested.ToString(), new CookieOptions
                {
                    HttpOnly = true,
                    IsEssential = true,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UtcNow.AddDays(1)
                });
                previewRole = requested;
            }
            else if (Request.Cookies.TryGetValue(RoleCookie, out var saved) &&
                     TryParseRole(saved, out var remembered))
            {
                previewRole = remembered;
            }
        }
#endif

        _shell = await userShellService.BuildShellAsync(User, previewRole);
        ViewData["Shell"] = _shell;
        await next();
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var mock = DashboardViewModel.CreateMock(_shell, KokuTime.ManilaNow(timeProvider));
        var live = await announcementService.GetDashboardDataAsync(userId, _shell.Role);

        // Announcements, subject filters, and enrollment standing come from KokuDb;
        // Deadlines, Schedule, and NextUp remain sample data until Calendar & To-Do services (#15) are wired.
        var model = new DashboardViewModel
        {
            Shell = _shell,
            CurrentUserId = userId,
            NextUp = mock.NextUp,
            SubjectFilters = live.SubjectFilters,
            ModalSubjects = live.ModalSubjects,
            Announcements = live.ActiveAnnouncements.ToList(),
            Deadlines = mock.Deadlines,
            Schedule = mock.Schedule,
            CompletedTaskCount = mock.CompletedTaskCount,
            EnrollmentStatus = live.EnrollmentStatus,
            EnrolledSubjects = live.EnrolledSubjects,
            EnrolledSubjectCount = live.EnrolledSubjects.Count,
            TotalSubjectCount = live.TotalSubjectCount
        };

        return View(model);
    }

    [AllowAnonymous]
    public IActionResult Privacy() => View();

#if DEBUG
    private bool IsLocalHost()
    {
        var host = Request.Host.Host;
        return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) || host == "127.0.0.1";
    }

    private static bool TryParseRole(string? value, out UserRole role)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "admin": role = UserRole.Admin; return true;
            case "officer": role = UserRole.Officer; return true;
            case "student": role = UserRole.Student; return true;
            default: role = UserRole.Student; return false;
        }
    }
#endif
}
