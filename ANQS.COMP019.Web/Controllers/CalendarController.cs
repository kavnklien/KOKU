using System.Globalization;
using System.Security.Claims;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Enums;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ANQS.COMP019.Web.Controllers;

[Authorize(Policy = "ActiveUser")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CalendarController(
    IUserShellService userShellService,
    IToDoService toDoService,
    TimeProvider timeProvider,
    ISubjectService? subjectService = null,
    ICalendarService? calendarService = null) : Controller
{
    private UserShell? _shell;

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

    [HttpGet("/Calendar")]
    [HttpGet("/Calendar/Index")]
    public Task<IActionResult> Index() => RenderCalendar(openCreateOnLoad: false);

    [HttpGet("/Calendar/Create")]
    public Task<IActionResult> Create() => RenderCalendar(openCreateOnLoad: true);

    private async Task<IActionResult> RenderCalendar(bool openCreateOnLoad)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        var shell = _shell ?? await userShellService.BuildShellAsync(User);
        ViewData["Shell"] = shell;
        ViewData["Active"] = "Calendar";
        ViewData["Title"] = "Calendar & Tasks";

        var manilaNow = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), KokuTime.ManilaZone);
        var tasks = (await toDoService.GetMyTasksAsync(userId))
            .Select(t =>
            {
                var isPersonal = !t.CalendarID.HasValue || CalendarScheduleCodec.IsPersonalTask(t.Calendar);
                var authorUser = t.Calendar?.User;
                var authorName = isPersonal
                    ? shell.FullName
                    : (authorUser is not null
                        ? $"{authorUser.FirstName} {authorUser.LastName}".Trim()
                        : string.Empty);
                var canManage = isPersonal
                    || shell.IsAdmin
                    || (shell.IsOfficer &&
                        t.Calendar is not null &&
                        string.Equals(t.Calendar.UserId, userId, StringComparison.Ordinal));

                return new CalendarTaskItem
                {
                    Id = t.ToDoID,
                    CalendarId = t.CalendarID,
                    Title = t.Calendar?.Title ?? t.CustomTitle ?? "Task",
                    CourseCode = t.Calendar?.CourseCode ?? "General",
                    Scope = isPersonal ? "Personal" : "Class",
                    DueAt = t.Calendar?.Deadline is DateTime utc
                        ? new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)) : null,
                    IsCompleted = t.Status == ToDoStatus.Completed,
                    IsMissing = t.Status == ToDoStatus.Missing,
                    Notes = t.Calendar?.Body ?? string.Empty,
                    AuthorName = authorName,
                    AuthorRole = isPersonal ? shell.Role.ToString() : (string.Equals(t.Calendar?.UserId, userId, StringComparison.Ordinal) ? shell.Role.ToString() : "Officer"),
                    CanManage = canManage
                };
            }).ToList();

        var availableSubjects = new List<string> { "General" };
        var subjectInstructors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (subjectService is not null)
        {
            var catalog = await subjectService.GetCatalogAsync();
            foreach (var subject in catalog.Subjects)
            {
                if (!string.IsNullOrWhiteSpace(subject.CourseCode))
                {
                    if (!availableSubjects.Contains(subject.CourseCode, StringComparer.OrdinalIgnoreCase))
                    {
                        availableSubjects.Add(subject.CourseCode);
                    }

                    if (!string.IsNullOrWhiteSpace(subject.InstructorName))
                    {
                        subjectInstructors[subject.CourseCode] = subject.InstructorName.Trim();
                    }
                }
            }
        }

        // Load persisted class schedule entries (and their per-date exceptions) from KokuDb.
        var schedule = new List<CalendarClassSession>();
        var exceptions = new List<ScheduleException>();
        if (calendarService is not null)
        {
            var visibleCalendars = await calendarService.GetVisibleEntriesAsync(userId);
            foreach (var entry in visibleCalendars)
            {
                if (!CalendarScheduleCodec.IsScheduleEntry(entry))
                {
                    continue;
                }

                var authorName = entry.User is not null
                    ? $"{entry.User.FirstName} {entry.User.LastName}".Trim()
                    : string.Empty;
                var canManage = shell.IsAdmin
                    || (shell.IsOfficer &&
                        string.Equals(entry.UserId, userId, StringComparison.Ordinal));
                var authorRole = string.Equals(entry.UserId, userId, StringComparison.Ordinal)
                    ? shell.Role.ToString()
                    : "Admin";

                var (session, entryExceptions) = CalendarScheduleCodec.ToClassSession(
                    entry,
                    authorName,
                    authorRole,
                    canManage);

                schedule.Add(session);
                exceptions.AddRange(entryExceptions);
            }
        }

        var events = CalendarSeedStore.GetSpecialEvents();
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
            Role = shell.Role,
            CurrentUserName = shell.FullName,
            TodayDayKey = CalendarSeedStore.DayKeyFor(manilaNow),
            TodayIsoDate = manilaNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ReferenceNow = manilaNow,
            OpenCreateOnLoad = openCreateOnLoad,
            IsEmptyPreview = isEmptyPreview,
            AvailableSubjects = availableSubjects,
            SubjectInstructors = subjectInstructors,
            Schedule = schedule,
            Exceptions = exceptions,
            Events = events,
            Tasks = tasks
        };

        return View("Index", model);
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
