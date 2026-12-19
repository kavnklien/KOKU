using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace ANQS.COMP019.Web.Models;

/// <summary>
/// View model for KOKU's Google Calendar-inspired Calendar &amp; Tasks planner (Issue #14).
/// Reuses <see cref="UserRole"/> from DashboardViewModel.cs.
/// </summary>
public sealed class CalendarViewModel
{
    public static readonly IReadOnlyList<string> CourseCodes = new[]
    {
        "COMP 005",
        "COMP 006",
        "COMP 009",
        "COMP 019",
        "COSC 201",
        "MATH 018",
        "GEED 008",
        "PATHFIT 003"
    };

    public static readonly IReadOnlyList<string> Subjects =
        new[] { "General" }.Concat(CourseCodes).ToList();

    public static readonly IReadOnlyList<string> Modalities = new[]
    {
        "F2F",
        "Online",
        "Async"
    };

    public static readonly IReadOnlyList<(string Key, string ShortLabel, string FullLabel)> WeekDays = new[]
    {
        ("Mon", "Mon", "Monday"),
        ("Tue", "Tue", "Tuesday"),
        ("Wed", "Wed", "Wednesday"),
        ("Thu", "Thu", "Thursday"),
        ("Fri", "Fri", "Friday"),
        ("Sat", "Sat", "Saturday"),
        ("Sun", "Sun", "Sunday")
    };

    public UserRole Role { get; set; } = UserRole.Student;

    public string CurrentUserName { get; set; } = string.Empty;

    public string CurrentRoleLabel => Role.ToString();

    /// <summary>True for Admin and Officer: enables creating Class Deadlines and Schedule Entries.</summary>
    public bool CanManageClassItems => Role is UserRole.Admin or UserRole.Officer;

    /// <summary>Day key ("Mon".."Sun") highlighted as today in Manila time (UTC+8).</summary>
    public string TodayDayKey { get; set; } = "Fri";

    /// <summary>ISO date string (yyyy-MM-dd) for Today in Manila time.</summary>
    public string TodayIsoDate { get; set; } = "2026-12-18";

    public DateTimeOffset ReferenceNow { get; set; }

    /// <summary>Opens the Add modal on load when navigated via /Calendar/Create.</summary>
    public bool OpenCreateOnLoad { get; set; }

    /// <summary>True on localhost ?empty=1 Day-1 preview.</summary>
    public bool IsEmptyPreview { get; set; }

    /// <summary>Live course codes from KokuDb.Subjects prefixed with "General".</summary>
    public IReadOnlyList<string> AvailableSubjects { get; set; } = new[] { "General" };

    /// <summary>Optional assigned instructor/professor per active course code for authenticated form auto-fill.</summary>
    public Dictionary<string, string> SubjectInstructors { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public bool HasCatalogCourses => AvailableSubjects.Count > 1;

    public List<CalendarClassSession> Schedule { get; set; } = new();

    public List<ScheduleException> Exceptions { get; set; } = new();

    public List<CalendarSpecialEvent> Events { get; set; } = new();

    public List<CalendarTaskItem> Tasks { get; set; } = new();
}

/// <summary>
/// A BSCS 2-5 class session (weekly recurring or one-time) using structured StartTime / EndTime (HH:mm).
/// </summary>
public sealed class CalendarClassSession
{
    public int Id { get; set; }

    public string CourseCode { get; set; } = string.Empty;

    public string CourseTitle { get; set; } = string.Empty;

    /// <summary>"Mon".."Sun" for weekly recurring classes.</summary>
    public string DayKey { get; set; } = "Mon";

    public string DayLabel { get; set; } = "Monday";

    /// <summary>24-hour start time ("HH:mm"), cleanly mapped to &lt;input type="time"&gt;.</summary>
    public string StartTime { get; set; } = "09:00";

    /// <summary>24-hour end time ("HH:mm"), cleanly mapped to &lt;input type="time"&gt;.</summary>
    public string EndTime { get; set; } = "11:00";

    /// <summary>"Weekly" or "OneTime".</summary>
    public string Recurrence { get; set; } = "Weekly";

    /// <summary>Optional ISO date ("yyyy-MM-dd") when Recurrence is "OneTime".</summary>
    public string? StartDate { get; set; }

    /// <summary>Optional inclusive end ISO date ("yyyy-MM-dd") for multi-day entries.</summary>
    public string? EndDate { get; set; }

    public bool IsAllDay { get; set; }

    public string Location { get; set; } = string.Empty;

    /// <summary>"F2F", "Online", or "Async" (Asynchronous).</summary>
    public string Modality { get; set; } = "F2F";

    public string ModalityLabel => Modality switch
    {
        "Async" => "Asynchronous",
        "Online" => "Online",
        _ => "F2F"
    };

    public string Instructor { get; set; } = string.Empty;

    public string AuthorName { get; set; } = string.Empty;

    /// <summary>"Admin" or "Officer".</summary>
    public string AuthorRole { get; set; } = "Admin";

    public bool CanManage { get; set; }

    public string Notes { get; set; } = string.Empty;

    public int SortMinutes => ParseMinutes(StartTime);

    public string TimeSlot => IsAllDay
        ? "All day"
        : $"{FormatClock(StartTime)} – {FormatClock(EndTime)}";

    private static int ParseMinutes(string hhmm) =>
        TimeOnly.TryParseExact(hhmm, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
            ? t.Hour * 60 + t.Minute
            : 0;

    private static string FormatClock(string hhmm) =>
        TimeOnly.TryParseExact(hhmm, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
            ? t.ToString("h:mm tt", CultureInfo.InvariantCulture)
            : hhmm;
}

/// <summary>
/// Per-date override for a recurring weekly <see cref="CalendarClassSession"/> (Google Calendar-style
/// "This session only" cancel/reschedule without altering past or future weeks).
///
/// TODO (Issue #15 — EF Core ScheduleExceptions table):
/// Add DbSet&lt;ScheduleException&gt; ScheduleExceptions with unique index on (ScheduleEntryId, OriginalDate):
///   - Id (int, PK)
///   - ScheduleEntryId (int, FK -&gt; Calendars.CalendarID, Cascade delete)
///   - OriginalDate (DateOnly / date column, required)
///   - Status (nvarchar(16): "Cancelled" | "Modified", required)
///   - NewDate (DateOnly?, nullable)
///   - NewStartTime (TimeOnly? / nvarchar(5), nullable)
///   - NewEndTime (TimeOnly? / nvarchar(5), nullable)
///   - NewModality (nvarchar(12): "F2F" | "Online" | "Async", nullable)
///   - NewLocation (nvarchar(80), nullable)
///   - NewInstructor (nvarchar(80), nullable)
///   - NewNotes (nvarchar(500), nullable)
///   - Reason (nvarchar(120), nullable)
///   - UpdatedByUserName (nvarchar(120), required) / UpdatedByUserId (FK -&gt; AspNetUsers.Id)
///   - UpdatedAt (datetimeoffset, required)
/// </summary>
public sealed class ScheduleException
{
    public int Id { get; set; }

    public int ScheduleEntryId { get; set; }

    /// <summary>Original recurring date being overridden ("yyyy-MM-dd").</summary>
    [Required]
    [StringLength(10)]
    public string OriginalDate { get; set; } = string.Empty;

    /// <summary>"Cancelled" or "Modified".</summary>
    [Required]
    [StringLength(16)]
    public string Status { get; set; } = "Cancelled";

    /// <summary>Optional target date ("yyyy-MM-dd") when moved to another date.</summary>
    [StringLength(10)]
    public string? NewDate { get; set; }

    [StringLength(5)]
    public string? NewStartTime { get; set; }

    [StringLength(5)]
    public string? NewEndTime { get; set; }

    /// <summary>Optional modality override: "F2F", "Online", or "Async".</summary>
    [StringLength(12)]
    public string? NewModality { get; set; }

    [StringLength(80)]
    public string? NewLocation { get; set; }

    [StringLength(80)]
    public string? NewInstructor { get; set; }

    [StringLength(500)]
    public string? NewNotes { get; set; }

    /// <summary>Optional short advisory note (e.g., "Weather suspension", "Makeup class").</summary>
    [StringLength(120)]
    public string? Reason { get; set; }

    public string UpdatedByUserName { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>
/// A concrete class occurrence resolved for a specific date after skipping no-class holidays and
/// applying any matching <see cref="ScheduleException"/> overrides.
/// </summary>
public sealed class ResolvedClassOccurrence
{
    public int ScheduleEntryId { get; set; }
    public int? ExceptionId { get; set; }
    public string Date { get; set; } = string.Empty;
    public string OriginalDate { get; set; } = string.Empty;
    public string? MovedToDate { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string StartTime { get; set; } = "09:00";
    public string EndTime { get; set; } = "11:00";
    public bool IsAllDay { get; set; }
    public string Location { get; set; } = string.Empty;
    public string Modality { get; set; } = "F2F";
    public string Instructor { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorRole { get; set; } = "Admin";
    public bool IsRecurring { get; set; } = true;
    public bool IsCancelled { get; set; }
    public bool IsMovedOrigin { get; set; }
    public bool IsModified { get; set; }
    public string? Reason { get; set; }

    public int SortMinutes =>
        TimeOnly.TryParseExact(StartTime, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
            ? t.Hour * 60 + t.Minute
            : 0;

    public string TimeSlot => IsAllDay
        ? "All day"
        : $"{Fmt(StartTime)} – {Fmt(EndTime)}";

    private static string Fmt(string hhmm) =>
        TimeOnly.TryParseExact(hhmm, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
            ? t.ToString("h:mm tt", CultureInfo.InvariantCulture)
            : hhmm;
}

/// <summary>Academic calendar holidays and multi-day campus/exam banners.</summary>
public sealed class CalendarSpecialEvent
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>"Holiday" or "Exam".</summary>
    public string Kind { get; set; } = "Holiday";

    /// <summary>Inclusive start date ("yyyy-MM-dd").</summary>
    public string StartDate { get; set; } = string.Empty;

    /// <summary>Inclusive end date ("yyyy-MM-dd").</summary>
    public string EndDate { get; set; } = string.Empty;

    public bool IsAllDay { get; set; } = true;

    /// <summary>When true (e.g., PH Holidays), suppresses regular weekly recurring classes on this date.</summary>
    public bool IsNoClass { get; set; }

    public string CourseCode { get; set; } = "General";

    public string Notes { get; set; } = string.Empty;
}

/// <summary>One class deadline or personal to-do item in the planner and To-Do rail.</summary>
public sealed class CalendarTaskItem
{
    public int Id { get; set; }

    public int? CalendarId { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>"General" or a BSCS 2-5 course code.</summary>
    public string CourseCode { get; set; } = "General";

    /// <summary>"Class" or "Personal".</summary>
    public string Scope { get; set; } = "Personal";

    public DateTimeOffset? DueAt { get; set; }

    /// <summary>Optional inclusive end date ("yyyy-MM-dd") for multi-day tasks.</summary>
    public string? EndDate { get; set; }

    public bool IsAllDay { get; set; }

    public bool IsUrgent { get; set; }

    public bool IsCompleted { get; set; }

    public bool IsMissing { get; set; }

    public string Notes { get; set; } = string.Empty;

    public string AuthorName { get; set; } = string.Empty;

    /// <summary>"Admin", "Officer", or "Student".</summary>
    public string AuthorRole { get; set; } = "Student";

    public bool CanManage { get; set; }
}

/// <summary>
/// Model-binding DTO ready for Issue #15 [HttpPost] Create/Edit endpoints
/// (maps to Entities.Calendar and Entities.ToDo in ApplicationDbContext).
/// </summary>
public sealed class CalendarItemFormInput
{
    public int Id { get; set; }

    /// <summary>"Personal", "Class", or "Schedule".</summary>
    [Required(ErrorMessage = "Item type is required.")]
    [StringLength(20)]
    public string ItemType { get; set; } = "Personal";

    [Required(ErrorMessage = "Title is required.")]
    [StringLength(120, ErrorMessage = "Title must be 120 characters or fewer.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Subject is required.")]
    [StringLength(20)]
    public string CourseCode { get; set; } = "General";

    public DateTimeOffset? DueAt { get; set; }

    public bool IsAllDay { get; set; }

    public bool IsUrgent { get; set; }

    /// <summary>"Weekly" or "OneTime" for schedule entries.</summary>
    [StringLength(16)]
    public string Recurrence { get; set; } = "Weekly";

    [StringLength(10)]
    public string? StartDate { get; set; }

    [StringLength(10)]
    public string? EndDate { get; set; }

    [StringLength(10)]
    public string? DayKey { get; set; }

    /// <summary>Structured 24-hour start time ("HH:mm").</summary>
    [StringLength(5)]
    public string? StartTime { get; set; }

    /// <summary>Structured 24-hour end time ("HH:mm").</summary>
    [StringLength(5)]
    public string? EndTime { get; set; }

    [StringLength(80)]
    public string? Location { get; set; }

    [StringLength(12)]
    public string? Modality { get; set; }

    [StringLength(80)]
    public string? Instructor { get; set; }

    /// <summary>"Single" (this session only) or "All" (entire weekly series) when editing/cancelling.</summary>
    [StringLength(12)]
    public string EditScope { get; set; } = "Single";

    [StringLength(10)]
    public string? OriginalDate { get; set; }

    [StringLength(120, ErrorMessage = "Reason must be 120 characters or fewer.")]
    public string? Reason { get; set; }

    [StringLength(500, ErrorMessage = "Notes must be 500 characters or fewer.")]
    public string? Notes { get; set; }
}
