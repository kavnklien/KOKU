using System.Globalization;
using System.Text.Json;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
using ANQS.COMP019.Web.Models.Enums;
using Calendar = ANQS.COMP019.Web.Models.Entities.Calendar;

namespace ANQS.COMP019.Web.Services;

/// <summary>
/// Pure helper for encoding/decoding persisted schedule metadata in <see cref="Calendar.Body"/>
/// (zero EF Core migrations), identifying personal-task backing rows, and mapping <see cref="ToDo"/>
/// rows into Dashboard <see cref="DeadlineItem"/> view models consistently.
/// </summary>
public static class CalendarScheduleCodec
{
    public const string PersonalTaskLink = "koku://personal";
    public const string ScheduleBodyPrefix = "<!--KOKU_SCHED_V1:";
    public const string ScheduleBodySuffix = "-->";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public sealed class ScheduleBodyMetadata
    {
        public string Recurrence { get; set; } = "Weekly";
        public string DayKey { get; set; } = "Mon";
        public string? StartDate { get; set; }
        public string StartTime { get; set; } = "09:00";
        public string EndTime { get; set; } = "11:00";
        public string Modality { get; set; } = "F2F";
        public string Location { get; set; } = string.Empty;
        public string Instructor { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public List<ScheduleException> Exceptions { get; set; } = new();
    }

    public static bool IsPersonalTask(Calendar? calendar) =>
        calendar is not null &&
        string.Equals(calendar.Link, PersonalTaskLink, StringComparison.OrdinalIgnoreCase);

    public static bool IsScheduleEntry(Calendar? calendar) =>
        calendar is not null &&
        !IsPersonalTask(calendar) &&
        calendar.StartTime.HasValue;

    public static bool IsClassDeadline(Calendar? calendar) =>
        calendar is not null &&
        !IsPersonalTask(calendar) &&
        !calendar.StartTime.HasValue &&
        calendar.Deadline.HasValue;

    public static string EncodeScheduleBody(ScheduleBodyMetadata metadata)
    {
        var json = JsonSerializer.Serialize(metadata, JsonOptions);
        return $"{ScheduleBodyPrefix}{json}{ScheduleBodySuffix}";
    }

    public static bool TryDecodeScheduleBody(string? body, out ScheduleBodyMetadata? metadata)
    {
        metadata = null;
        if (string.IsNullOrWhiteSpace(body))
        {
            return false;
        }

        var trimmed = body.Trim();
        if (!trimmed.StartsWith(ScheduleBodyPrefix, StringComparison.Ordinal) ||
            !trimmed.EndsWith(ScheduleBodySuffix, StringComparison.Ordinal))
        {
            return false;
        }

        var json = trimmed.Substring(
            ScheduleBodyPrefix.Length,
            trimmed.Length - ScheduleBodyPrefix.Length - ScheduleBodySuffix.Length);

        try
        {
            metadata = JsonSerializer.Deserialize<ScheduleBodyMetadata>(json, JsonOptions);
            return metadata is not null;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static (CalendarClassSession Session, List<ScheduleException> Exceptions) ToClassSession(
        Calendar calendar,
        string authorName,
        string authorRole,
        bool canManage)
    {
        var startManila = calendar.StartTime.HasValue
            ? KokuTime.ToManila(calendar.StartTime.Value)
            : DateTime.MinValue;
        var endManila = calendar.EndTime.HasValue
            ? KokuTime.ToManila(calendar.EndTime.Value)
            : (calendar.StartTime.HasValue ? startManila.AddHours(1) : DateTime.MinValue);

        var fallbackDayKey = DayKeyOf(startManila.DayOfWeek);

        if (TryDecodeScheduleBody(calendar.Body, out var meta) && meta is not null)
        {
            var recurrence = string.Equals(meta.Recurrence, "OneTime", StringComparison.OrdinalIgnoreCase)
                ? "OneTime"
                : "Weekly";
            var dayKey = NormalizeDayKey(meta.DayKey, fallbackDayKey);
            var startDate = recurrence == "OneTime"
                ? (!string.IsNullOrWhiteSpace(meta.StartDate)
                    ? meta.StartDate
                    : startManila.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                : null;
            var modality = NormalizeModality(meta.Modality);

            var session = new CalendarClassSession
            {
                Id = calendar.CalendarID,
                CourseCode = string.IsNullOrWhiteSpace(calendar.CourseCode) ? "General" : calendar.CourseCode,
                CourseTitle = calendar.Title,
                DayKey = dayKey,
                DayLabel = DayLabelOf(dayKey),
                StartTime = NormalizeClock(meta.StartTime, startManila.ToString("HH:mm", CultureInfo.InvariantCulture)),
                EndTime = NormalizeClock(meta.EndTime, endManila.ToString("HH:mm", CultureInfo.InvariantCulture)),
                Recurrence = recurrence,
                StartDate = startDate,
                EndDate = startDate,
                IsAllDay = false,
                Location = meta.Location?.Trim() ?? string.Empty,
                Modality = modality,
                Instructor = meta.Instructor?.Trim() ?? string.Empty,
                AuthorName = authorName,
                AuthorRole = authorRole,
                CanManage = canManage,
                Notes = meta.Notes?.Trim() ?? string.Empty
            };

            var exceptions = new List<ScheduleException>();
            if (meta.Exceptions is not null)
            {
                var nextExId = 1;
                foreach (var ex in meta.Exceptions)
                {
                    if (ex is null || string.IsNullOrWhiteSpace(ex.OriginalDate))
                    {
                        continue;
                    }

                    exceptions.Add(new ScheduleException
                    {
                        Id = ex.Id > 0 ? ex.Id : nextExId++,
                        ScheduleEntryId = calendar.CalendarID,
                        OriginalDate = ex.OriginalDate.Trim(),
                        Status = string.Equals(ex.Status, "Modified", StringComparison.OrdinalIgnoreCase)
                            ? "Modified"
                            : "Cancelled",
                        NewDate = string.IsNullOrWhiteSpace(ex.NewDate) ? null : ex.NewDate.Trim(),
                        NewStartTime = string.IsNullOrWhiteSpace(ex.NewStartTime) ? null : ex.NewStartTime.Trim(),
                        NewEndTime = string.IsNullOrWhiteSpace(ex.NewEndTime) ? null : ex.NewEndTime.Trim(),
                        NewModality = string.IsNullOrWhiteSpace(ex.NewModality) ? null : NormalizeModality(ex.NewModality),
                        NewLocation = ex.NewLocation,
                        NewInstructor = ex.NewInstructor,
                        NewNotes = ex.NewNotes,
                        Reason = string.IsNullOrWhiteSpace(ex.Reason) ? null : ex.Reason.Trim(),
                        UpdatedByUserName = string.IsNullOrWhiteSpace(ex.UpdatedByUserName) ? authorName : ex.UpdatedByUserName,
                        UpdatedAt = ex.UpdatedAt
                    });
                }
            }

            return (session, exceptions);
        }

        // Plain Calendar row with StartTime (e.g., created directly via /api/calendar).
        var plainStartDate = startManila.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var plainSession = new CalendarClassSession
        {
            Id = calendar.CalendarID,
            CourseCode = string.IsNullOrWhiteSpace(calendar.CourseCode) ? "General" : calendar.CourseCode,
            CourseTitle = calendar.Title,
            DayKey = fallbackDayKey,
            DayLabel = DayLabelOf(fallbackDayKey),
            StartTime = startManila.ToString("HH:mm", CultureInfo.InvariantCulture),
            EndTime = endManila.ToString("HH:mm", CultureInfo.InvariantCulture),
            Recurrence = "OneTime",
            StartDate = plainStartDate,
            EndDate = plainStartDate,
            IsAllDay = false,
            Location = calendar.Link?.Trim() ?? string.Empty,
            Modality = string.IsNullOrWhiteSpace(calendar.Link) ? "F2F" : "Online",
            Instructor = string.Empty,
            AuthorName = authorName,
            AuthorRole = authorRole,
            CanManage = canManage,
            Notes = calendar.Body?.Trim() ?? string.Empty
        };

        return (plainSession, new List<ScheduleException>());
    }

    public static DeadlineItem BuildDashboardDeadlineItem(ToDo task, DateTime manilaNow)
    {
        var isDone = task.Status == ToDoStatus.Completed;
        var isMissing = task.Status == ToDoStatus.Missing;
        var courseCode = string.IsNullOrWhiteSpace(task.Calendar?.CourseCode)
            ? (IsPersonalTask(task.Calendar) || !task.CalendarID.HasValue ? "Personal" : "General")
            : task.Calendar!.CourseCode!;

        string dueLabel;
        string tone;
        string dueDetail = string.Empty;

        if (task.Calendar?.Deadline is DateTime dueUtc)
        {
            var dueManila = KokuTime.ToManila(dueUtc);
            dueDetail = dueManila.ToString("ddd, MMM d, yyyy h:mm tt", CultureInfo.InvariantCulture);

            if (isDone)
            {
                dueLabel = "Completed";
                tone = "week";
            }
            else if (isMissing)
            {
                dueLabel = "Missing";
                tone = "missing";
            }
            else
            {
                var dayDiff = (dueManila.Date - manilaNow.Date).Days;
                if (dayDiff <= 0)
                {
                    dueLabel = "Due Today";
                    tone = "soon";
                }
                else if (dayDiff == 1)
                {
                    dueLabel = "Due Tomorrow";
                    tone = "soon";
                }
                else if (dayDiff <= 6)
                {
                    dueLabel = $"Due {dueManila.ToString("ddd", CultureInfo.InvariantCulture)}";
                    tone = "week";
                }
                else
                {
                    dueLabel = $"Due {dueManila.ToString("MMM d", CultureInfo.InvariantCulture)}";
                    tone = "week";
                }
            }
        }
        else
        {
            dueLabel = isDone ? "Completed" : (isMissing ? "Missing" : "Pending");
            tone = isMissing ? "missing" : "week";
        }

        return new DeadlineItem
        {
            Id = task.ToDoID,
            Title = task.Calendar?.Title ?? task.CustomTitle ?? "Task",
            CourseCode = courseCode,
            IsDone = isDone,
            IsMissing = isMissing,
            DueLabel = dueLabel,
            Tone = tone,
            DueDetail = dueDetail
        };
    }

    private static string DayKeyOf(DayOfWeek dow) => dow switch
    {
        DayOfWeek.Monday => "Mon",
        DayOfWeek.Tuesday => "Tue",
        DayOfWeek.Wednesday => "Wed",
        DayOfWeek.Thursday => "Thu",
        DayOfWeek.Friday => "Fri",
        DayOfWeek.Saturday => "Sat",
        _ => "Sun"
    };

    private static string NormalizeDayKey(string? value, string fallback) => value?.Trim().ToLowerInvariant() switch
    {
        "mon" or "monday" => "Mon",
        "tue" or "tuesday" => "Tue",
        "wed" or "wednesday" => "Wed",
        "thu" or "thursday" => "Thu",
        "fri" or "friday" => "Fri",
        "sat" or "saturday" => "Sat",
        "sun" or "sunday" => "Sun",
        _ => fallback
    };

    private static string DayLabelOf(string dayKey) => dayKey switch
    {
        "Mon" => "Monday",
        "Tue" => "Tuesday",
        "Wed" => "Wednesday",
        "Thu" => "Thursday",
        "Fri" => "Friday",
        "Sat" => "Saturday",
        _ => "Sunday"
    };

    private static string NormalizeModality(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "online" => "Online",
        "async" or "asynchronous" => "Async",
        _ => "F2F"
    };

    private static string NormalizeClock(string? value, string fallback)
    {
        if (!string.IsNullOrWhiteSpace(value) &&
            TimeOnly.TryParseExact(value.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
        {
            return t.ToString("HH:mm", CultureInfo.InvariantCulture);
        }

        return fallback;
    }
}
