using System.Diagnostics;
using System.Globalization;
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
    IAnnouncementService announcementService,
    TimeProvider? timeProvider = null,
    ICalendarService? calendarService = null) : Controller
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

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        var clock = timeProvider ?? TimeProvider.System;
        var manilaNow = KokuTime.ManilaNow(clock);

        var myTasks = await tasks.GetMyTasksAsync(userId);
        var items = myTasks
            .OrderBy(t => t.Status == Models.Enums.ToDoStatus.Completed ? 1 : 0)
            .ThenBy(t => t.Calendar?.Deadline ?? DateTime.MaxValue)
            .ThenBy(t => t.ToDoID)
            .Select(t => CalendarScheduleCodec.BuildDashboardDeadlineItem(t, manilaNow))
            .ToList();

        var todaySchedule = new List<ScheduleItem>();
        NextUpItem? nextUp = null;

        if (calendarService is not null)
        {
            var visibleCalendars = await calendarService.GetVisibleEntriesAsync(userId);
            var sessions = new List<CalendarClassSession>();
            var exceptions = new List<ScheduleException>();

            foreach (var entry in visibleCalendars)
            {
                if (!CalendarScheduleCodec.IsScheduleEntry(entry))
                {
                    continue;
                }

                var authorName = entry.User is not null
                    ? $"{entry.User.FirstName} {entry.User.LastName}".Trim()
                    : string.Empty;
                var (session, entryExceptions) = CalendarScheduleCodec.ToClassSession(
                    entry,
                    authorName,
                    "Admin",
                    canManage: false);

                sessions.Add(session);
                exceptions.AddRange(entryExceptions);
            }

            if (sessions.Count > 0)
            {
                var holidays = CalendarSeedStore.GetSpecialEvents();
                var todayDate = DateOnly.FromDateTime(manilaNow.Date);
                var nowMinutes = manilaNow.Hour * 60 + manilaNow.Minute;

                var todayOccurrences = CalendarSeedStore.ResolveOccurrencesForRange(
                        todayDate,
                        todayDate,
                        sessions,
                        holidays,
                        exceptions)
                    .Where(o => !o.IsCancelled && !o.IsMovedOrigin)
                    .OrderBy(o => o.SortMinutes)
                    .ToList();

                todaySchedule = todayOccurrences.Select(o => new ScheduleItem
                {
                    CourseCode = o.CourseCode,
                    Title = o.CourseTitle,
                    TimeSlot = o.TimeSlot,
                    Room = string.IsNullOrWhiteSpace(o.Location) ? "Self-paced module" : o.Location,
                    Modality = o.Modality,
                    Instructor = o.Instructor,
                    IsCancelled = o.IsCancelled,
                    IsModified = o.IsModified,
                    StatusNote = o.Reason ?? string.Empty
                }).ToList();

                var nextToday = todayOccurrences.FirstOrDefault(o => o.SortMinutes >= nowMinutes);
                if (nextToday is not null)
                {
                    nextUp = new NextUpItem
                    {
                        Label = "UPCOMING CLASS",
                        Title = $"{nextToday.CourseCode} — {nextToday.CourseTitle}",
                        When = $"{todayDate.ToString("ddd, MMM d", CultureInfo.InvariantCulture)} · {nextToday.TimeSlot}",
                        Room = string.IsNullOrWhiteSpace(nextToday.Location) ? "Self-paced module" : nextToday.Location,
                        DetailsUrl = "/Calendar"
                    };
                }
                else
                {
                    var upcoming = CalendarSeedStore.ResolveOccurrencesForRange(
                            todayDate.AddDays(1),
                            todayDate.AddDays(7),
                            sessions,
                            holidays,
                            exceptions)
                        .FirstOrDefault(o => !o.IsCancelled && !o.IsMovedOrigin);

                    if (upcoming is not null &&
                        DateOnly.TryParseExact(upcoming.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var upDate))
                    {
                        nextUp = new NextUpItem
                        {
                            Label = "UPCOMING CLASS",
                            Title = $"{upcoming.CourseCode} — {upcoming.CourseTitle}",
                            When = $"{upDate.ToString("ddd, MMM d", CultureInfo.InvariantCulture)} · {upcoming.TimeSlot}",
                            Room = string.IsNullOrWhiteSpace(upcoming.Location) ? "Self-paced module" : upcoming.Location,
                            DetailsUrl = "/Calendar"
                        };
                    }
                }
            }
        }

        if (nextUp is null)
        {
            var nextDeadline = items.FirstOrDefault(d => !d.IsDone && !d.IsMissing);
            nextUp = nextDeadline is not null
                ? new NextUpItem
                {
                    Label = "NEXT DEADLINE",
                    Title = nextDeadline.Title,
                    When = string.IsNullOrWhiteSpace(nextDeadline.DueDetail)
                        ? nextDeadline.DueLabel
                        : $"{nextDeadline.DueLabel} · {nextDeadline.DueDetail}",
                    Room = string.Empty,
                    DetailsUrl = "/Calendar"
                }
                : new NextUpItem
                {
                    Label = "PLANNER & TASKS",
                    Title = "No classes scheduled yet",
                    When = "View your deadlines and tasks in Calendar & Tasks",
                    Room = string.Empty,
                    DetailsUrl = "/Calendar"
                };
        }

        var live = await announcementService.GetDashboardDataAsync(userId, _shell.Role);
        var model = new DashboardViewModel
        {
            Shell = _shell,
            CurrentUserId = userId,
            NextUp = nextUp,
            SubjectFilters = live.SubjectFilters,
            ModalSubjects = live.ModalSubjects,
            Announcements = live.ActiveAnnouncements.ToList(),
            Deadlines = items,
            Schedule = todaySchedule,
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
