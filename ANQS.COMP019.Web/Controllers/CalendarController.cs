using System.Globalization;
using System.Security.Claims;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Enums;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ANQS.COMP019.Web.Controllers;

[Authorize(Policy = "ActiveUser")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CalendarController(
    IUserShellService userShellService,
    IToDoService toDoService,
    TimeProvider timeProvider) : Controller
{
    [HttpGet("/Calendar")]
    [HttpGet("/Calendar/Index")]
    public Task<IActionResult> Index() => RenderCalendar(openCreateOnLoad: false);

    [HttpGet("/Calendar/Create")]
    public Task<IActionResult> Create() => RenderCalendar(openCreateOnLoad: true);

    private async Task<IActionResult> RenderCalendar(bool openCreateOnLoad)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        var shell = await userShellService.BuildShellAsync(User);
        ViewData["Shell"] = shell;
        ViewData["Active"] = "Calendar";
        ViewData["Title"] = "Calendar & Tasks";

        var manilaNow = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), KokuTime.ManilaZone);
        var tasks = (await toDoService.GetMyTasksAsync(userId))
            .Select(t => new CalendarTaskItem
            {
                Id = t.ToDoID,
                Title = t.Calendar?.Title ?? t.CustomTitle ?? "Task",
                CourseCode = t.Calendar?.CourseCode ?? "General",
                Scope = t.CalendarID.HasValue ? "Class" : "Personal",
                DueAt = t.Calendar?.Deadline is DateTime utc
                    ? new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)) : null,
                IsCompleted = t.Status == ToDoStatus.Completed,
                IsMissing = t.Status == ToDoStatus.Missing,
                Notes = t.Calendar?.Body ?? string.Empty
            }).ToList();

        // The recurring timetable, exceptions and holidays still use the Calendar preview.
        var schedule = CalendarSeedStore.GetWeeklySchedule();
        var exceptions = CalendarSeedStore.GetScheduleExceptions(manilaNow);
        var events = CalendarSeedStore.GetSpecialEvents();
        var isEmptyPreview = false;

#if DEBUG
        // Day-1 empty state preview (localhost only): /Calendar?empty=1
        if (Request.Host.Host is ("localhost" or "127.0.0.1") && Request.Query["empty"] == "1")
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
            Schedule = schedule,
            Exceptions = exceptions,
            Events = events,
            Tasks = tasks
        };

        return View("Index", model);
    }
}
