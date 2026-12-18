using System.Globalization;

namespace ANQS.COMP019.Web.Models;

/// <summary>
/// Calendar date/occurrence helpers and static Philippine national holidays.
/// Hardcoded dump class schedules, mock exams, schedule overrides, and mock tasks have been removed
/// so Calendar &amp; Dashboard stay clean and synced with live KokuDb data.
/// </summary>
public static class CalendarSeedStore
{
    public static readonly TimeSpan ManilaOffset = TimeSpan.FromHours(8);

    public static DateTimeOffset ManilaNow(DateTimeOffset? now = null) =>
        (now ?? DateTimeOffset.UtcNow).ToOffset(ManilaOffset);

    public static string DayKeyFor(DateTimeOffset manilaNow) => manilaNow.DayOfWeek switch
    {
        DayOfWeek.Monday => "Mon",
        DayOfWeek.Tuesday => "Tue",
        DayOfWeek.Wednesday => "Wed",
        DayOfWeek.Thursday => "Thu",
        DayOfWeek.Friday => "Fri",
        DayOfWeek.Saturday => "Sat",
        _ => "Sun"
    };

    /// <summary>Returns no hardcoded dump class sessions.</summary>
    public static List<CalendarClassSession> GetWeeklySchedule() => new();

    /// <summary>
    /// Static Philippine national holidays only (no fake exam windows or dump schedules).
    /// </summary>
    public static List<CalendarSpecialEvent> GetSpecialEvents() => new()
    {
        new CalendarSpecialEvent
        {
            Id = 501,
            Title = "Bonifacio Day",
            Kind = "Holiday",
            StartDate = "2026-11-30",
            EndDate = "2026-11-30",
            IsAllDay = true,
            IsNoClass = true,
            Notes = "Regular Philippine holiday. No regular classes."
        },
        new CalendarSpecialEvent
        {
            Id = 502,
            Title = "Immaculate Conception",
            Kind = "Holiday",
            StartDate = "2026-12-08",
            EndDate = "2026-12-08",
            IsAllDay = true,
            IsNoClass = true,
            Notes = "Special non-working holiday in the Philippines. No regular classes."
        },
        new CalendarSpecialEvent
        {
            Id = 504,
            Title = "Christmas Eve",
            Kind = "Holiday",
            StartDate = "2026-12-24",
            EndDate = "2026-12-24",
            IsAllDay = true,
            IsNoClass = true,
            Notes = "Special non-working holiday. No regular classes."
        },
        new CalendarSpecialEvent
        {
            Id = 505,
            Title = "Christmas Day",
            Kind = "Holiday",
            StartDate = "2026-12-25",
            EndDate = "2026-12-25",
            IsAllDay = true,
            IsNoClass = true,
            Notes = "Regular Philippine holiday. No regular classes."
        },
        new CalendarSpecialEvent
        {
            Id = 506,
            Title = "Rizal Day",
            Kind = "Holiday",
            StartDate = "2026-12-30",
            EndDate = "2026-12-30",
            IsAllDay = true,
            IsNoClass = true,
            Notes = "Regular Philippine holiday. No regular classes."
        },
        new CalendarSpecialEvent
        {
            Id = 507,
            Title = "New Year's Eve",
            Kind = "Holiday",
            StartDate = "2026-12-31",
            EndDate = "2026-12-31",
            IsAllDay = true,
            IsNoClass = true,
            Notes = "Special non-working holiday. No regular classes."
        },
        new CalendarSpecialEvent
        {
            Id = 508,
            Title = "New Year's Day",
            Kind = "Holiday",
            StartDate = "2027-01-01",
            EndDate = "2027-01-01",
            IsAllDay = true,
            IsNoClass = true,
            Notes = "Regular Philippine holiday. No regular classes."
        }
    };

    /// <summary>Returns no hardcoded mock tasks (live tasks come from KokuDb via IToDoService).</summary>
    public static List<CalendarTaskItem> GetTasks(UserShell shell, DateTimeOffset? now = null) => new();

    /// <summary>Returns no hardcoded mock schedule exceptions.</summary>
    public static List<ScheduleException> GetScheduleExceptions(DateTimeOffset? now = null) => new();

    /// <summary>
    /// Resolves recurring + one-time class sessions across [startDate..endDate], skipping no-class holidays
    /// and applying matching per-date <see cref="ScheduleException"/> overrides without altering other weeks.
    /// </summary>
    public static List<ResolvedClassOccurrence> ResolveOccurrencesForRange(
        DateOnly startDate,
        DateOnly endDate,
        IReadOnlyList<CalendarClassSession> schedule,
        IReadOnlyList<CalendarSpecialEvent> events,
        IReadOnlyList<ScheduleException> exceptions)
    {
        var results = new List<ResolvedClassOccurrence>();
        var scheduleById = schedule.ToDictionary(s => s.Id);
        var exByEntryAndOrig = exceptions
            .GroupBy(e => (e.ScheduleEntryId, e.OriginalDate))
            .ToDictionary(g => g.Key, g => g.Last());

        for (var d = startDate; d <= endDate; d = d.AddDays(1))
        {
            var ymd = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var dk = d.DayOfWeek switch
            {
                DayOfWeek.Monday => "Mon",
                DayOfWeek.Tuesday => "Tue",
                DayOfWeek.Wednesday => "Wed",
                DayOfWeek.Thursday => "Thu",
                DayOfWeek.Friday => "Fri",
                DayOfWeek.Saturday => "Sat",
                _ => "Sun"
            };

            var isNoClass = events.Any(e => e.IsNoClass
                && string.CompareOrdinal(ymd, e.StartDate) >= 0
                && string.CompareOrdinal(ymd, e.EndDate) <= 0);

            foreach (var s in schedule)
            {
                var isOneTime = string.Equals(s.Recurrence, "OneTime", StringComparison.OrdinalIgnoreCase);
                if (!isOneTime && isNoClass) continue;

                var matches = isOneTime
                    ? string.Equals(s.StartDate, ymd, StringComparison.Ordinal)
                    : string.Equals(s.DayKey, dk, StringComparison.OrdinalIgnoreCase);
                if (!matches) continue;

                if (!isOneTime && exByEntryAndOrig.TryGetValue((s.Id, ymd), out var ex))
                {
                    if (string.Equals(ex.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                    {
                        results.Add(new ResolvedClassOccurrence
                        {
                            ScheduleEntryId = s.Id,
                            ExceptionId = ex.Id,
                            Date = ymd,
                            OriginalDate = ymd,
                            CourseCode = s.CourseCode,
                            CourseTitle = s.CourseTitle,
                            StartTime = s.StartTime,
                            EndTime = s.EndTime,
                            IsAllDay = s.IsAllDay,
                            Location = s.Location,
                            Modality = s.Modality,
                            Instructor = s.Instructor,
                            Notes = s.Notes,
                            AuthorName = s.AuthorName,
                            AuthorRole = s.AuthorRole,
                            IsRecurring = true,
                            IsCancelled = true,
                            Reason = ex.Reason
                        });
                    }
                    else if (!string.IsNullOrWhiteSpace(ex.NewDate) && !string.Equals(ex.NewDate, ymd, StringComparison.Ordinal))
                    {
                        // Moved to a different date: leave a clear "Moved" marker on OriginalDate.
                        results.Add(new ResolvedClassOccurrence
                        {
                            ScheduleEntryId = s.Id,
                            ExceptionId = ex.Id,
                            Date = ymd,
                            OriginalDate = ymd,
                            MovedToDate = ex.NewDate,
                            CourseCode = s.CourseCode,
                            CourseTitle = s.CourseTitle,
                            StartTime = s.StartTime,
                            EndTime = s.EndTime,
                            IsAllDay = s.IsAllDay,
                            Location = s.Location,
                            Modality = s.Modality,
                            Instructor = s.Instructor,
                            Notes = s.Notes,
                            AuthorName = s.AuthorName,
                            AuthorRole = s.AuthorRole,
                            IsRecurring = true,
                            IsMovedOrigin = true,
                            Reason = ex.Reason
                        });
                    }
                    else
                    {
                        // Modified on the same date: apply overrides for this date only.
                        results.Add(new ResolvedClassOccurrence
                        {
                            ScheduleEntryId = s.Id,
                            ExceptionId = ex.Id,
                            Date = ymd,
                            OriginalDate = ymd,
                            CourseCode = s.CourseCode,
                            CourseTitle = s.CourseTitle,
                            StartTime = !string.IsNullOrWhiteSpace(ex.NewStartTime) ? ex.NewStartTime : s.StartTime,
                            EndTime = !string.IsNullOrWhiteSpace(ex.NewEndTime) ? ex.NewEndTime : s.EndTime,
                            IsAllDay = s.IsAllDay,
                            Location = ex.NewLocation ?? s.Location,
                            Modality = !string.IsNullOrWhiteSpace(ex.NewModality) ? ex.NewModality : s.Modality,
                            Instructor = ex.NewInstructor ?? s.Instructor,
                            Notes = ex.NewNotes ?? s.Notes,
                            AuthorName = s.AuthorName,
                            AuthorRole = s.AuthorRole,
                            IsRecurring = true,
                            IsModified = true,
                            Reason = ex.Reason
                        });
                    }
                }
                else
                {
                    results.Add(new ResolvedClassOccurrence
                    {
                        ScheduleEntryId = s.Id,
                        Date = ymd,
                        OriginalDate = ymd,
                        CourseCode = s.CourseCode,
                        CourseTitle = s.CourseTitle,
                        StartTime = s.StartTime,
                        EndTime = s.EndTime,
                        IsAllDay = s.IsAllDay,
                        Location = s.Location,
                        Modality = s.Modality,
                        Instructor = s.Instructor,
                        Notes = s.Notes,
                        AuthorName = s.AuthorName,
                        AuthorRole = s.AuthorRole,
                        IsRecurring = !isOneTime
                    });
                }
            }
        }

        // Emit moved-target occurrences whose NewDate lands inside [startDate..endDate].
        var startYmd = startDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var endYmd = endDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        foreach (var ex in exceptions)
        {
            if (!string.Equals(ex.Status, "Modified", StringComparison.OrdinalIgnoreCase)) continue;
            if (string.IsNullOrWhiteSpace(ex.NewDate) || string.Equals(ex.NewDate, ex.OriginalDate, StringComparison.Ordinal)) continue;
            if (string.CompareOrdinal(ex.NewDate, startYmd) < 0 || string.CompareOrdinal(ex.NewDate, endYmd) > 0) continue;
            if (!scheduleById.TryGetValue(ex.ScheduleEntryId, out var s)) continue;

            results.Add(new ResolvedClassOccurrence
            {
                ScheduleEntryId = s.Id,
                ExceptionId = ex.Id,
                Date = ex.NewDate,
                OriginalDate = ex.OriginalDate,
                CourseCode = s.CourseCode,
                CourseTitle = s.CourseTitle,
                StartTime = !string.IsNullOrWhiteSpace(ex.NewStartTime) ? ex.NewStartTime : s.StartTime,
                EndTime = !string.IsNullOrWhiteSpace(ex.NewEndTime) ? ex.NewEndTime : s.EndTime,
                IsAllDay = s.IsAllDay,
                Location = ex.NewLocation ?? s.Location,
                Modality = !string.IsNullOrWhiteSpace(ex.NewModality) ? ex.NewModality : s.Modality,
                Instructor = ex.NewInstructor ?? s.Instructor,
                Notes = ex.NewNotes ?? s.Notes,
                AuthorName = s.AuthorName,
                AuthorRole = s.AuthorRole,
                IsRecurring = true,
                IsModified = true,
                Reason = ex.Reason
            });
        }

        return results
            .OrderBy(o => o.Date, StringComparer.Ordinal)
            .ThenBy(o => o.SortMinutes)
            .ToList();
    }

    public static List<ResolvedClassOccurrence> GetClassesForDate(DateOnly date, DateTimeOffset? now = null) =>
        ResolveOccurrencesForRange(date, date, GetWeeklySchedule(), GetSpecialEvents(), GetScheduleExceptions(now));

    /// <summary>Today's class sessions projected via the shared occurrence resolver for Dashboard.</summary>
    public static List<ScheduleItem> GetDashboardSchedule(DateTimeOffset? now = null)
    {
        var anchor = ManilaNow(now);
        var targetDate = DateOnly.FromDateTime(anchor.Date);
        if (anchor.DayOfWeek == DayOfWeek.Sunday)
        {
            targetDate = targetDate.AddDays(1);
        }

        return GetClassesForDate(targetDate, anchor)
            .Where(o => !o.IsCancelled && !o.IsMovedOrigin)
            .Select(o => new ScheduleItem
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
            })
            .ToList();
    }

    /// <summary>Next upcoming active class projected via the shared occurrence resolver for Dashboard's hero card.</summary>
    public static NextUpItem GetNextUp(DateTimeOffset? now = null)
    {
        var anchor = ManilaNow(now);
        var targetDate = DateOnly.FromDateTime(anchor.Date);
        if (anchor.DayOfWeek == DayOfWeek.Sunday)
        {
            targetDate = targetDate.AddDays(1);
        }

        var nowMinutes = anchor.Hour * 60 + anchor.Minute;
        var activeToday = GetClassesForDate(targetDate, anchor)
            .Where(o => !o.IsCancelled && !o.IsMovedOrigin)
            .OrderBy(o => o.SortMinutes)
            .ToList();

        var next = activeToday.FirstOrDefault(s => s.SortMinutes >= nowMinutes)
            ?? activeToday.LastOrDefault();

        if (next is not null)
        {
            var datePart = targetDate.ToString("ddd, MMM d", CultureInfo.InvariantCulture);
            return new NextUpItem
            {
                Label = "UPCOMING CLASS",
                Title = $"{next.CourseCode} — {next.CourseTitle}",
                When = $"{datePart} · {next.TimeSlot}",
                Room = string.IsNullOrWhiteSpace(next.Location) ? "Self-paced module" : next.Location,
                DetailsUrl = "/Calendar"
            };
        }

        // Fall back to the next non-cancelled class in the upcoming 7 days (e.g., on a PH holiday).
        var upcoming = ResolveOccurrencesForRange(
                targetDate.AddDays(1),
                targetDate.AddDays(7),
                GetWeeklySchedule(),
                GetSpecialEvents(),
                GetScheduleExceptions(anchor))
            .FirstOrDefault(o => !o.IsCancelled && !o.IsMovedOrigin);

        if (upcoming is not null && DateOnly.TryParseExact(upcoming.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var upDate))
        {
            return new NextUpItem
            {
                Label = "UPCOMING CLASS",
                Title = $"{upcoming.CourseCode} — {upcoming.CourseTitle}",
                When = $"{upDate.ToString("ddd, MMM d", CultureInfo.InvariantCulture)} · {upcoming.TimeSlot}",
                Room = string.IsNullOrWhiteSpace(upcoming.Location) ? "Self-paced module" : upcoming.Location,
                DetailsUrl = "/Calendar"
            };
        }

        var fallback = GetWeeklySchedule().FirstOrDefault();
        if (fallback is not null)
        {
            return new NextUpItem
            {
                Label = "UPCOMING CLASS",
                Title = $"{fallback.CourseCode} — {fallback.CourseTitle}",
                When = $"{fallback.DayLabel} · {fallback.TimeSlot}",
                Room = fallback.Location,
                DetailsUrl = "/Calendar"
            };
        }

        return new NextUpItem
        {
            Label = "PLANNER & TASKS",
            Title = "No classes scheduled yet",
            When = "View deadlines and tasks in Calendar & Tasks",
            Room = string.Empty,
            DetailsUrl = "/Calendar"
        };
    }

    /// <summary>
    /// Top upcoming (strictly future) pending class deadlines for Dashboard's "Upcoming Deadlines" widget.
    /// Overdue/missing items are excluded here so Dashboard never shows past dates as upcoming.
    /// </summary>
    public static List<DeadlineItem> GetDashboardDeadlines(UserShell shell, DateTimeOffset? now = null)
    {
        var anchor = ManilaNow(now);

        return GetTasks(shell, anchor)
            .Where(t => !t.IsCompleted && t.Scope == "Class" && t.DueAt > anchor)
            .OrderBy(t => t.DueAt)
            .Take(3)
            .Select(t =>
            {
                var (label, tone) = FormatDueBadge(t.DueAt!.Value, anchor);
                return new DeadlineItem
                {
                    Id = t.Id,
                    Title = t.Title,
                    CourseCode = t.CourseCode,
                    DueLabel = label,
                    DueDetail = t.DueAt!.Value.ToString("ddd, MMM d · h:mm tt", CultureInfo.InvariantCulture),
                    Tone = tone,
                    IsDone = t.IsCompleted
                };
            })
            .ToList();
    }

    /// <summary>Completed task count synced with CalendarSeedStore for Dashboard's KPI card.</summary>
    public static int GetCompletedTaskCount(UserShell shell, DateTimeOffset? now = null) =>
        GetTasks(shell, now).Count(t => t.IsCompleted);

    /// <summary>Pending upcoming task count synced with CalendarSeedStore for Dashboard's KPI card.</summary>
    public static int GetPendingTaskCount(UserShell shell, DateTimeOffset? now = null)
    {
        var anchor = ManilaNow(now);
        return GetTasks(shell, anchor).Count(t => !t.IsCompleted && t.DueAt > anchor);
    }

    private static (string Label, string Tone) FormatDueBadge(DateTimeOffset dueAt, DateTimeOffset now)
    {
        if (dueAt <= now) return ("Overdue", "soon");
        var dayDiff = (dueAt.Date - now.Date).Days;
        if (dayDiff == 0) return ("Due Today", "soon");
        if (dayDiff == 1) return ("Due Tomorrow", "soon");
        if (dayDiff <= 6) return ($"Due {dueAt.ToString("ddd", CultureInfo.InvariantCulture)}", "week");
        return ($"Due {dueAt.ToString("MMM d", CultureInfo.InvariantCulture)}", "week");
    }
}
