using System.Reflection;
using System.Security.Claims;
using ANQS.COMP019.Web.Controllers;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
using ANQS.COMP019.Web.Models.Enums;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NUnit.Framework;

namespace ANQS.COMP019.Tests;

[TestFixture]
public class DashboardSyncAndNotificationTests
{
    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class DashboardFixture(
        IReadOnlyList<ToDo> todos,
        IReadOnlyList<Calendar>? calendars = null,
        UserShell? shell = null)
        : IToDoService, ICalendarService, IUserShellService, IAnnouncementService
    {
        public Task<UserShell> BuildShellAsync(ClaimsPrincipal principal, UserRole? roleOverride = null) =>
            Task.FromResult(shell ?? UserShell.ForRole(roleOverride ?? UserRole.Student));

        public Task<IReadOnlyList<ToDo>> GetMyTasksAsync(string userId) =>
            Task.FromResult(todos);

        public Task<ToDo?> GetMyTaskAsync(int toDoId, string userId) => throw new NotSupportedException();
        public Task<ToDo> CreatePersonalAsync(PersonalTaskInputModel model, string userId) => throw new NotSupportedException();
        public Task<ToDo?> UpdatePersonalAsync(int toDoId, PersonalTaskInputModel model, string userId) => throw new NotSupportedException();
        public Task<bool> DeletePersonalAsync(int toDoId, string userId) => throw new NotSupportedException();
        public Task<bool> CompleteAsync(int toDoId, string userId) => throw new NotSupportedException();
        public Task<bool> ReopenAsync(int toDoId, string userId) => throw new NotSupportedException();
        public Task<int> AssignCalendarTasksAsync(int calendarId, string userId) => throw new NotSupportedException();

        public Task<IReadOnlyList<Calendar>> GetVisibleEntriesAsync(string userId) =>
            Task.FromResult<IReadOnlyList<Calendar>>(calendars ?? Array.Empty<Calendar>());

        public Task<Calendar?> GetVisibleEntryAsync(int calendarId, string userId) => throw new NotSupportedException();
        public Task<Calendar> CreateAsync(CalendarInputModel model, string userId) => throw new NotSupportedException();
        public Task<Calendar?> UpdateAsync(int calendarId, CalendarInputModel model, string userId) => throw new NotSupportedException();
        public Task<bool> ArchiveAsync(int calendarId, string userId) => throw new NotSupportedException();

        public Task<DashboardAnnouncementsData> GetDashboardDataAsync(string userId, UserRole effectiveRole) =>
            Task.FromResult(new DashboardAnnouncementsData(
                ActiveAnnouncements: Array.Empty<AnnouncementBoardItem>(),
                SubjectFilters: ["General", "COMP 019"],
                ModalSubjects: ["General", "COMP 019"],
                EnrollmentStatus: "Regular",
                EnrolledSubjects: ["COMP 019"],
                TotalSubjectCount: 1));

        public Task<AnnouncementsViewModel> GetBoardAsync(string userId, UserRole effectiveRole, string currentUserName) => throw new NotSupportedException();
        public Task<AnnouncementActionResult> CreateAsync(string actingUserId, AnnouncementInputModel input) => throw new NotSupportedException();
        public Task<AnnouncementActionResult> EditAsync(string actingUserId, AnnouncementInputModel input) => throw new NotSupportedException();
        public Task<AnnouncementActionResult> TogglePinAsync(string actingUserId, int announcementId) => throw new NotSupportedException();
        public Task<AnnouncementActionResult> DeleteAsync(string actingUserId, int announcementId) => throw new NotSupportedException();
    }

    [Test]
    public async Task DashboardSyncsPendingMissingAndCompletedTasksFromToDoService()
    {
        // Arrange: 2026-12-19 08:00 Manila (00:00 UTC)
        var fixedNowUtc = new DateTimeOffset(2026, 12, 19, 0, 0, 0, TimeSpan.Zero);
        var clock = new FixedTimeProvider(fixedNowUtc);

        var persistedTasks = new List<ToDo>
        {
            // Personal task due today (2026-12-19 11:59 PM Manila = 15:59 UTC)
            new()
            {
                ToDoID = 10,
                UserId = "user-1",
                CalendarID = 100,
                Status = ToDoStatus.Pending,
                Calendar = new Calendar
                {
                    CalendarID = 100,
                    UserId = "user-1",
                    CourseCode = null,
                    Title = "Review SQL slides",
                    Deadline = new DateTime(2026, 12, 19, 15, 59, 0, DateTimeKind.Utc),
                    Link = CalendarScheduleCodec.PersonalTaskLink
                }
            },
            // Overdue class deadline (Missing)
            new()
            {
                ToDoID = 11,
                UserId = "user-1",
                CalendarID = 101,
                Status = ToDoStatus.Missing,
                Calendar = new Calendar
                {
                    CalendarID = 101,
                    UserId = "admin-1",
                    CourseCode = "COMP 019",
                    Title = "Lab 3 Submission",
                    Deadline = new DateTime(2026, 12, 18, 15, 59, 0, DateTimeKind.Utc)
                }
            },
            // Completed class deadline
            new()
            {
                ToDoID = 12,
                UserId = "user-1",
                CalendarID = 102,
                Status = ToDoStatus.Completed,
                Calendar = new Calendar
                {
                    CalendarID = 102,
                    UserId = "admin-1",
                    CourseCode = "COMP 019",
                    Title = "Final Pitch Deck",
                    Deadline = new DateTime(2026, 12, 20, 15, 59, 0, DateTimeKind.Utc)
                }
            }
        };

        var fixture = new DashboardFixture(persistedTasks);
        var controller = new HomeController(fixture, fixture, fixture, clock, fixture)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, "user-1")], "Test"))
                }
            }
        };

        // Act
        var result = (ViewResult)await controller.Index();
        var model = (DashboardViewModel)result.Model!;
        var summary = ToDoSummaryResponse.FromTasks(persistedTasks);

        // Assert: Dashboard KPI counts match ToDoSummaryResponse identically
        Assert.That(model.PendingTaskCount, Is.EqualTo(summary.Pending));
        Assert.That(model.MissingTaskCount, Is.EqualTo(summary.Missing));
        Assert.That(model.CompletedTaskCount, Is.EqualTo(summary.Completed));
        Assert.That(model.Deadlines, Has.Count.EqualTo(3));

        // Incomplete tasks appear before completed tasks, with Manila-aligned labels
        Assert.That(model.Deadlines[0].Id, Is.EqualTo(11));
        Assert.That(model.Deadlines[0].DueLabel, Is.EqualTo("Missing"));
        Assert.That(model.Deadlines[0].Tone, Is.EqualTo("missing"));

        Assert.That(model.Deadlines[1].Id, Is.EqualTo(10));
        Assert.That(model.Deadlines[1].CourseCode, Is.EqualTo("Personal"));
        Assert.That(model.Deadlines[1].DueLabel, Is.EqualTo("Due Today"));
        Assert.That(model.Deadlines[1].Tone, Is.EqualTo("soon"));

        Assert.That(model.Deadlines[2].Id, Is.EqualTo(12));
        Assert.That(model.Deadlines[2].IsDone, Is.True);
    }

    [Test]
    public async Task DashboardAndCalendarDecodePersistedScheduleEntriesAndExceptions()
    {
        // Arrange: Saturday 2026-12-19 08:00 Manila
        var fixedNowUtc = new DateTimeOffset(2026, 12, 19, 0, 0, 0, TimeSpan.Zero);
        var clock = new FixedTimeProvider(fixedNowUtc);

        var body = CalendarScheduleCodec.EncodeScheduleBody(new CalendarScheduleCodec.ScheduleBodyMetadata
        {
            Recurrence = "Weekly",
            DayKey = "Sat",
            StartTime = "10:30",
            EndTime = "13:30",
            Modality = "Online",
            Location = "Google Meet",
            Instructor = "Sample Instructor",
            Notes = "Bring laptops",
            Exceptions =
            [
                new ScheduleException
                {
                    Id = 1,
                    ScheduleEntryId = 55,
                    OriginalDate = "2026-12-26",
                    Status = "Cancelled",
                    Reason = "Holiday break"
                }
            ]
        });

        var persistedSchedule = new Calendar
        {
            CalendarID = 55,
            UserId = "admin-1",
            CourseCode = "COMP 019",
            Title = "Applications Development",
            StartTime = new DateTime(2026, 12, 19, 2, 30, 0, DateTimeKind.Utc),
            EndTime = new DateTime(2026, 12, 19, 5, 30, 0, DateTimeKind.Utc),
            Body = body
        };

        var fixture = new DashboardFixture(Array.Empty<ToDo>(), [persistedSchedule]);
        var calController = new CalendarController(fixture, fixture, clock, calendarService: fixture)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, "admin-1")], "Test"))
                }
            }
        };

        var homeController = new HomeController(fixture, fixture, fixture, clock, fixture)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, "admin-1")], "Test"))
                }
            }
        };

        // Act
        var calModel = (CalendarViewModel)((ViewResult)await calController.Index()).Model!;
        var dashModel = (DashboardViewModel)((ViewResult)await homeController.Index()).Model!;

        // Assert: Calendar loads persisted schedule + exception; Dashboard shows today's class
        Assert.That(calModel.Schedule, Has.Count.EqualTo(1));
        Assert.That(calModel.Schedule[0].Id, Is.EqualTo(55));
        Assert.That(calModel.Schedule[0].Modality, Is.EqualTo("Online"));
        Assert.That(calModel.Schedule[0].Location, Is.EqualTo("Google Meet"));
        Assert.That(calModel.Exceptions, Has.Count.EqualTo(1));
        Assert.That(calModel.Exceptions[0].OriginalDate, Is.EqualTo("2026-12-26"));

        Assert.That(dashModel.Schedule, Has.Count.EqualTo(1));
        Assert.That(dashModel.Schedule[0].CourseCode, Is.EqualTo("COMP 019"));
        Assert.That(dashModel.NextUp.Label, Is.EqualTo("UPCOMING CLASS"));
        Assert.That(dashModel.NextUp.Title, Does.Contain("COMP 019"));
    }

    [Test]
    public void NotificationReadStateClearsBadgeUntilNewEventArrives()
    {
        // Arrange
        var initialItems = new List<ShellNotificationItem>
        {
            new("1 pending account approval", "Review in Roster", "/Roster", "alert", EventKey: "pending-acct:1:abc"),
            new("Quiz 2 Posted", "Announcement · COMP 019", "/Announcements", "teal", EventKey: "ann:7:100"),
            new("Lab 4", "Due · COMP 019", "/Calendar", "neutral", EventKey: "todo:22:0:500")
        };

        // Act 1: Before marking read -> all 3 unread
        var (beforeItems, beforeUnread) = NotificationReadState.ApplyReadState(
            initialItems,
            NotificationReadState.ParseSeenKeys(null));

        // Act 2: Mark all 3 as seen
        var cookieVal = NotificationReadState.SerializeSeenKeys(
            Array.Empty<string>(),
            beforeItems.Select(i => i.EventKey));
        var seenSet = NotificationReadState.ParseSeenKeys(cookieVal);

        // Reload with same events -> 0 unread
        var (afterReload, unreadAfterReload) = NotificationReadState.ApplyReadState(initialItems, seenSet);

        // Completing a task removes it -> remaining items still 0 unread (no spurious badge)
        var afterCompletion = initialItems.Take(2).ToList();
        var (_, unreadAfterRemoval) = NotificationReadState.ApplyReadState(afterCompletion, seenSet);

        // A genuinely new announcement arrives -> 1 unread
        var withNewEvent = afterCompletion.Append(
            new ShellNotificationItem("Exam Schedule", "Announcement · General", "/Announcements", "alert", EventKey: "ann:8:200"))
            .ToList();
        var (withNewItems, unreadWithNew) = NotificationReadState.ApplyReadState(withNewEvent, seenSet);

        // Assert
        Assert.That(beforeUnread, Is.EqualTo(3));
        Assert.That(unreadAfterReload, Is.Zero);
        Assert.That(afterReload.All(i => !i.IsUnread), Is.True);
        Assert.That(unreadAfterRemoval, Is.Zero);
        Assert.That(unreadWithNew, Is.EqualTo(1));
        Assert.That(withNewItems.Count(i => i.IsUnread), Is.EqualTo(1));
        Assert.That(withNewItems.Single(i => i.IsUnread).EventKey, Is.EqualTo("ann:8:200"));
    }

    [Test]
    public void NotificationCookieNameIsScopedPerUserId()
    {
        // Arrange & Act
        var cookieA = NotificationReadState.GetCookieName("user-alpha-123");
        var cookieB = NotificationReadState.GetCookieName("user-beta-456");

        // Assert
        Assert.That(cookieA, Is.Not.EqualTo(cookieB));
        Assert.That(cookieA, Does.StartWith("koku_notif_seen_"));
        Assert.That(cookieA, Does.Not.Contain("user-alpha-123"));
    }

    private sealed class SubjectStub(IReadOnlyList<SubjectSummaryItem> subjects) : ISubjectService
    {
        public Task<SubjectCatalogViewModel> GetCatalogAsync() =>
            Task.FromResult(new SubjectCatalogViewModel { Subjects = subjects, ActiveCourseCount = subjects.Count });

        public Task<SubjectCatalogViewModel> GetAdminCatalogAsync(string? tab = null, string? termFilter = null) => throw new NotSupportedException();
        public Task<SubjectCatalogViewModel> GetStudentCoursesAsync(string userId) => throw new NotSupportedException();
        public Task<SubjectOperationResult> CreateFolderAsync(CreateCourseFolderViewModel model) => throw new NotSupportedException();
        public Task<SubjectOperationResult> EditFolderAsync(EditCourseFolderViewModel model) => throw new NotSupportedException();
        public Task<SubjectOperationResult> ArchiveFolderAsync(int folderId) => throw new NotSupportedException();
        public Task<SubjectOperationResult> RestoreFolderAsync(int folderId) => throw new NotSupportedException();
        public Task<SubjectOperationResult> ToggleShareLinkAsync(int folderId, bool enabled) => throw new NotSupportedException();
        public Task<SubjectOperationResult> RegenerateShareLinkAsync(int folderId) => throw new NotSupportedException();
        public Task<SubjectOperationResult> DeleteFolderAsync(int folderId) => throw new NotSupportedException();
        public Task<SubjectOperationResult> CreateAsync(CreateSubjectViewModel model) => throw new NotSupportedException();
        public Task<SubjectOperationResult> UpdateAsync(EditSubjectViewModel model) => throw new NotSupportedException();
        public Task<SubjectOperationResult> ArchiveAsync(string courseCode) => throw new NotSupportedException();
        public Task<SubjectOperationResult> RestoreAsync(string courseCode) => throw new NotSupportedException();
        public Task<SubjectOperationResult> DeleteAsync(string courseCode) => throw new NotSupportedException();
        public Task<CourseFolderJoinViewModel> GetJoinFolderAsync(string token, string? currentUserId, bool isActiveUser) => throw new NotSupportedException();
        public Task<SubjectOperationResult> JoinFolderAsync(string token, string userId, string enrollmentMode, IReadOnlyList<string>? selectedCourseCodes) => throw new NotSupportedException();
    }

    [Test]
    public async Task CalendarPopulatesSubjectInstructorsAndSkipsBlankValues()
    {
        // Arrange
        var fixture = new DashboardFixture(Array.Empty<ToDo>());
        var subjects = new SubjectStub(
        [
            new SubjectSummaryItem { CourseCode = "COMP 019", CourseTitle = "Application Development", InstructorName = "  Prof. Sample One  " },
            new SubjectSummaryItem { CourseCode = "MATH 018", CourseTitle = "Linear Algebra", InstructorName = "   " },
            new SubjectSummaryItem { CourseCode = "GEED 008", CourseTitle = "Ethics", InstructorName = null }
        ]);
        var controller = new CalendarController(fixture, fixture, TimeProvider.System, subjectService: subjects, calendarService: fixture)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, "admin-1")], "Test"))
                }
            }
        };

        // Act
        var model = (CalendarViewModel)((ViewResult)await controller.Index()).Model!;

        // Assert
        Assert.That(model.AvailableSubjects, Is.EqualTo(new[] { "General", "COMP 019", "MATH 018", "GEED 008" }));
        Assert.That(model.SubjectInstructors, Has.Count.EqualTo(1));
        Assert.That(model.SubjectInstructors["COMP 019"], Is.EqualTo("Prof. Sample One"));
        Assert.That(model.SubjectInstructors.ContainsKey("MATH 018"), Is.False);
        Assert.That(model.SubjectInstructors.ContainsKey("GEED 008"), Is.False);
        Assert.That(model.SubjectInstructors.ContainsKey("General"), Is.False);
    }

    [Test]
    public async Task NotificationsApiRequiresActiveUserAndAntiforgeryAndPersistsCookieOnMarkRead()
    {
        // Arrange
        var authAttr = typeof(NotificationsApiController).GetCustomAttribute<AuthorizeAttribute>();
        var csrfAttr = typeof(NotificationsApiController).GetCustomAttribute<AutoValidateAntiforgeryTokenAttribute>();
        var shell = new UserShell
        {
            FullName = "Sample Admin",
            Role = UserRole.Admin,
            UnreadNotificationCount = 1,
            Notifications =
            [
                new ShellNotificationItem("New Update", "Announcement · General", "/Announcements", "teal", EventKey: "ann:10:999", IsUnread: true)
            ]
        };

        var fixture = new DashboardFixture(Array.Empty<ToDo>(), shell: shell);
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "admin-42")], "Test"))
        };
        var controller = new NotificationsApiController(fixture)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };

        // Act
        var result = await controller.MarkRead();

        // Assert
        Assert.That(authAttr?.Policy, Is.EqualTo("ActiveUser"));
        Assert.That(csrfAttr, Is.Not.Null);
        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var setCookie = httpContext.Response.Headers.SetCookie.ToString();
        Assert.That(setCookie, Does.Contain(NotificationReadState.GetCookieName("admin-42")));
        Assert.That(setCookie, Does.Contain("ann%3A10%3A999").Or.Contain("ann:10:999"));
        Assert.That(setCookie, Does.Contain("httponly").IgnoreCase);
    }
}
