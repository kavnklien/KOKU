using System.Globalization;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ANQS.COMP019.Web.Controllers;

// TODO (Issue #15 — backend handoff):
// 1. Add class-level [Authorize] once ASP.NET Core Identity login flow is wired globally.
// 2. Replace CalendarSeedStore with live KokuDb queries against ApplicationDbContext.Calendars
//    (class schedules, multi-day exams/events & deadlines) and ApplicationDbContext.ToDos
//    (personal progress & personal tasks).
// 3. Wire [HttpPost] Create/Edit/Delete/ToggleComplete endpoints with [ValidateAntiForgeryToken]:
//    - ToggleComplete & Personal task CRUD: [Authorize] — strictly scoped to currentUserId.
//    - Class deadline / Schedule CRUD: [Authorize(Roles = "Admin,Officer")] — enforce ownership server-side:
//      Admin can manage all Class/Schedule entries; Officer can only edit/delete Class/Schedule entries
//      they created (entry.UserId == currentUserId && !authorIsAdmin — never Admin-created items).
public class CalendarController(IUserShellService userShellService) : Controller
{
    // Release / production default: least privilege.
    private UserShell _shell = UserShell.ForRole(UserRole.Student);

#if DEBUG
    private const string RoleCookie = "koku_role";
#endif

    public override async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        UserRole? previewRole = null;

#if DEBUG
        // DEV ONLY: same ?role=Admin|Officer|Student preview resolver + cookie as HomeController and AnnouncementsController.
        // Compiled out of Release builds so query-string preview never grants real permissions in production.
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

        if (User.Identity?.IsAuthenticated == true)
        {
            _shell = await userShellService.BuildShellAsync(User, previewRole);
        }
        else
        {
            _shell = UserShell.ForRole(previewRole ?? ResolveRoleFromClaims());
        }

        ViewData["Shell"] = _shell;
        await next();
    }

    // Explicit routes: default route defaults to Account/Login, so /Calendar needs explicit attributes.
    [HttpGet("/Calendar")]
    [HttpGet("/Calendar/Index")]
    public IActionResult Index() => RenderCalendar(openCreateOnLoad: false);

    [HttpGet("/Calendar/Create")]
    public IActionResult Create() => RenderCalendar(openCreateOnLoad: true);

    private IActionResult RenderCalendar(bool openCreateOnLoad)
    {
        ViewData["Active"] = "Calendar";
        ViewData["Title"] = "Calendar & Tasks";

        var manilaNow = CalendarSeedStore.ManilaNow();
        var schedule = CalendarSeedStore.GetWeeklySchedule();
        var exceptions = CalendarSeedStore.GetScheduleExceptions(manilaNow);
        var events = CalendarSeedStore.GetSpecialEvents();
        var tasks = CalendarSeedStore.GetTasks(_shell, manilaNow);
        var isEmptyPreview = false;

#if DEBUG
        // Day-1 empty state preview (localhost only): /Calendar?empty=1
        if (IsLocalHost() && Request.Query["empty"] == "1")
        {
            schedule = new List<CalendarClassSession>();
            exceptions = new List<ScheduleException>();
            events = new List<CalendarSpecialEvent>();
            tasks = new List<CalendarTaskItem>();
            isEmptyPreview = true;
        }
#endif

        var model = new CalendarViewModel
        {
            Role = _shell.Role,
            CurrentUserName = _shell.FullName,
            TodayDayKey = CalendarSeedStore.DayKeyFor(manilaNow),
            TodayIsoDate = manilaNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ReferenceNow = manilaNow,
            OpenCreateOnLoad = openCreateOnLoad,
            IsEmptyPreview = isEmptyPreview,
            Schedule = schedule,
            Exceptions = exceptions,
            Events = events,
            Tasks = tasks
        };

        return View("Index", model);
    }

    private UserRole ResolveRoleFromClaims()
    {
        if (User.IsInRole("Admin")) return UserRole.Admin;
        if (User.IsInRole("Officer")) return UserRole.Officer;
        return UserRole.Student;
    }

#if DEBUG
    private bool IsLocalHost()
    {
        var host = Request.Host.Host;
        return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
            || host == "127.0.0.1";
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
