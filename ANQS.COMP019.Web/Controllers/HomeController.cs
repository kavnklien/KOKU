using System.Diagnostics;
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
    IToDoService tasks,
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
        if (string.Equals(
                context.RouteData.Values["action"]?.ToString(),
                nameof(Error),
                StringComparison.OrdinalIgnoreCase))
        {
            _shell = new UserShell { FullName = "Guest", FirstName = "Guest", Role = UserRole.Student };
            ViewData["Shell"] = _shell;
            await next();
            return;
        }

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
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        var items = (await tasks.GetMyTasksAsync(userId))
            .OrderBy(t => t.Calendar?.Deadline ?? DateTime.MaxValue)
            .Select(t => new DeadlineItem
            {
                Id = t.ToDoID,
                Title = t.Calendar?.Title ?? t.CustomTitle ?? "Task",
                CourseCode = t.Calendar?.CourseCode ?? "General",
                IsDone = t.Status == Models.Enums.ToDoStatus.Completed,
                IsMissing = t.Status == Models.Enums.ToDoStatus.Missing,
                DueLabel = t.Status.ToString(),
                DueDetail = t.Calendar?.Deadline is DateTime due
                    ? KokuTime.ToManila(due).ToString("ddd, MMM d, yyyy h:mm tt") : ""
            }).ToList();

        var live = await announcementService.GetDashboardDataAsync(userId, _shell.Role);
        // Keep Dashboard schedule clean and free of hardcoded dump classes.
        var model = new DashboardViewModel
        {
            Shell = _shell,
            CurrentUserId = userId,
            NextUp = new NextUpItem
            {
                Label = "PLANNER & TASKS",
                Title = "No classes scheduled yet",
                When = "View your deadlines and tasks in Calendar & Tasks",
                Room = string.Empty,
                DetailsUrl = "/Calendar"
            },
            SubjectFilters = live.SubjectFilters,
            ModalSubjects = live.ModalSubjects,
            Announcements = live.ActiveAnnouncements.ToList(),
            Deadlines = items,
            Schedule = Array.Empty<ScheduleItem>(),
            EnrollmentStatus = live.EnrollmentStatus,
            EnrolledSubjects = live.EnrolledSubjects,
            EnrolledSubjectCount = live.EnrolledSubjects.Count,
            TotalSubjectCount = live.TotalSubjectCount
        };

        return View(model);
    }

    [AllowAnonymous]
    public IActionResult Privacy() => View();

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });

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
