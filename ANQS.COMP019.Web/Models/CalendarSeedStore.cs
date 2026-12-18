using System.Globalization;

namespace ANQS.COMP019.Web.Models;

/// <summary>
/// Single shared mock source of truth for the BSCS 2-5 weekly class schedule, December 2026 academic
/// holidays/exams, and deadlines/personal to-do tasks across CalendarController and HomeController.
///
/// MOCK DATA NOTE: Faculty names, room assignments, and exam/holiday entries below are realistic
/// placeholders aligned to the BSCS 2-5 COR until Issue #15 wires live KokuDb (Calendar &amp; ToDo).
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

    private static DateTimeOffset LocalAt(DateTimeOffset anchor, int addDays, int hour, int minute)
    {
        var d = anchor.AddDays(addDays);
        return new DateTimeOffset(d.Year, d.Month, d.Day, hour, minute, 0, ManilaOffset);
    }

    /// <summary>
    /// Official BSCS 2-5 COR weekly class schedule using structured StartTime/EndTime ("HH:mm").
    /// Mock faculty names &amp; online lab tags to be replaced from KokuDb in Issue #15.
    /// </summary>
    public static List<CalendarClassSession> GetWeeklySchedule() => new()
    {
        // Monday
        new CalendarClassSession
        {
            Id = 101,
            CourseCode = "COMP 006",
            CourseTitle = "Data Structures and Algorithms",
            DayKey = "Mon",
            DayLabel = "Monday",
            StartTime = "13:30",
            EndTime = "15:30",
            Recurrence = "Weekly",
            Location = "Room E408",
            Modality = "F2F",
            Instructor = "Prof. R. Santos",
            AuthorName = "Kavin Klien Quinto",
            AuthorRole = "Admin",
            Notes = "Lecture session. Bring graph & tree complexity handouts."
        },
        new CalendarClassSession
        {
            Id = 102,
            CourseCode = "COMP 009",
            CourseTitle = "Object-Oriented Programming",
            DayKey = "Mon",
            DayLabel = "Monday",
            StartTime = "16:30",
            EndTime = "18:30",
            Recurrence = "Weekly",
            Location = "Room E414",
            Modality = "F2F",
            Instructor = "Prof. M. Garcia",
            AuthorName = "Maria Santos",
            AuthorRole = "Officer",
            Notes = "Lecture session on design patterns and polymorphism."
        },

        // Tuesday
        new CalendarClassSession
        {
            Id = 103,
            CourseCode = "GEED 008",
            CourseTitle = "Ethics/Etika",
            DayKey = "Tue",
            DayLabel = "Tuesday",
            StartTime = "13:30",
            EndTime = "16:30",
            Recurrence = "Weekly",
            Location = "Room E414",
            Modality = "F2F",
            Instructor = "Prof. C. Bautista",
            AuthorName = "Kavin Klien Quinto",
            AuthorRole = "Admin",
            Notes = "Case discussion on professional and digital ethics."
        },
        new CalendarClassSession
        {
            Id = 104,
            CourseCode = "MATH 018",
            CourseTitle = "Linear Algebra with Simulation Software",
            DayKey = "Tue",
            DayLabel = "Tuesday",
            StartTime = "16:30",
            EndTime = "19:30",
            Recurrence = "Weekly",
            Location = "Room E414",
            Modality = "F2F",
            Instructor = "Prof. L. Mendoza",
            AuthorName = "Maria Santos",
            AuthorRole = "Officer",
            Notes = "Bring laptop or scientific calculator for matrix simulations."
        },

        // Thursday (Synchronous Online + 1 mock Async lab slot so F2F, Online, and Async can be inspected side-by-side)
        new CalendarClassSession
        {
            Id = 105,
            CourseCode = "COMP 006",
            CourseTitle = "Data Structures and Algorithms",
            DayKey = "Thu",
            DayLabel = "Thursday",
            StartTime = "13:30",
            EndTime = "16:30",
            Recurrence = "Weekly",
            Location = "Google Meet · Lab S502",
            Modality = "Online",
            Instructor = "Prof. R. Santos",
            AuthorName = "Kavin Klien Quinto",
            AuthorRole = "Admin",
            Notes = "Laboratory coding & repository code walkthrough."
        },
        // MOCK DATA: set to Async so F2F, Online, and Async modalities can be verified side-by-side.
        new CalendarClassSession
        {
            Id = 106,
            CourseCode = "COMP 009",
            CourseTitle = "Object-Oriented Programming",
            DayKey = "Thu",
            DayLabel = "Thursday",
            StartTime = "16:30",
            EndTime = "19:30",
            Recurrence = "Weekly",
            Location = "Canvas · Self-paced lab module",
            Modality = "Async",
            Instructor = "Prof. M. Garcia",
            AuthorName = "Maria Santos",
            AuthorRole = "Officer",
            Notes = "Asynchronous lab module and code submission checkpoint."
        },

        // Friday (Today — Dec 18, 2026)
        new CalendarClassSession
        {
            Id = 107,
            CourseCode = "PATHFIT 003",
            CourseTitle = "Physical Activity Towards Health and Fitness\u00A03",
            DayKey = "Fri",
            DayLabel = "Friday",
            StartTime = "11:00",
            EndTime = "13:00",
            Recurrence = "Weekly",
            Location = "PUP Gym",
            Modality = "F2F",
            Instructor = "Prof. D. Aquino",
            AuthorName = "Kavin Klien Quinto",
            AuthorRole = "Admin",
            Notes = "Wear complete PE uniform, rubber shoes, and bring water."
        },
        new CalendarClassSession
        {
            Id = 108,
            CourseCode = "COMP 019",
            CourseTitle = "Applications Development and Emerging Technologies",
            DayKey = "Fri",
            DayLabel = "Friday",
            StartTime = "16:00",
            EndTime = "21:00",
            Recurrence = "Weekly",
            Location = "Room E414 / S508",
            Modality = "F2F",
            Instructor = "Prof. Y. Esparrago",
            AuthorName = "Kavin Klien Quinto",
            AuthorRole = "Admin",
            Notes = "ANQS sprint demo check-in and integration review."
        },

        // Saturday
        new CalendarClassSession
        {
            Id = 109,
            CourseCode = "COMP 005",
            CourseTitle = "Discrete Structures\u00A02",
            DayKey = "Sat",
            DayLabel = "Saturday",
            StartTime = "10:30",
            EndTime = "13:30",
            Recurrence = "Weekly",
            Location = "Room E414",
            Modality = "F2F",
            Instructor = "Prof. A. Ramos",
            AuthorName = "John Reyes",
            AuthorRole = "Officer",
            Notes = "Graph theory, trees, and recurrence relations review."
        },
        new CalendarClassSession
        {
            Id = 110,
            CourseCode = "COSC 201",
            CourseTitle = "Logic Design and Digital Computer Circuits",
            DayKey = "Sat",
            DayLabel = "Saturday",
            StartTime = "13:30",
            EndTime = "16:30",
            Recurrence = "Weekly",
            Location = "Room E408",
            Modality = "F2F",
            Instructor = "Prof. R. Villanueva",
            AuthorName = "Kavin Klien Quinto",
            AuthorRole = "Admin",
            Notes = "Sequential circuits, Karnaugh maps, and flip-flop lab."
        }
    };

    /// <summary>
    /// Philippine holidays and mock BSCS 2-5 multi-day exam schedule for Nov 2026 – Jan 2027.
    /// MOCK DATA NOTE: Exam dates below are sample dates for Issue #14 preview until wired to KokuDb.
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
            Id = 503,
            Title = "Final & Departmental Exams",
            Kind = "Exam",
            StartDate = "2026-12-19",
            EndDate = "2026-12-21",
            IsAllDay = true,
            IsNoClass = false,
            Notes = "BSCS 2-5 final examination window. Bring your school ID, black or blue pen, and exam permit."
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

    /// <summary>
    /// Class deadlines and signed-in user's personal checklist items anchored to Manila <paramref name="now"/>.
    /// Includes Pending (upcoming), 1 Missing (overdue unchecked for testing the Missing tab), and Done items.
    /// </summary>
    // TODO(#15): In live KokuDb queries, PERSONAL tasks MUST filter strictly by OwnerUserId == currentUserId
    // so users can never view, toggle, edit, or delete another user's personal tasks.
    public static List<CalendarTaskItem> GetTasks(UserShell shell, DateTimeOffset? now = null)
    {
        var anchor = ManilaNow(now);
        var personalRole = shell.Role.ToString();
        var soonPersonal = anchor.Hour < 20
            ? LocalAt(anchor, 0, 21, 0)
            : LocalAt(anchor, 1, 10, 0);

        return new()
        {
            // Pending upcoming class deadlines
            new CalendarTaskItem
            {
                Id = 1,
                Title = "ANQS Project Demo Sign-up",
                CourseCode = "COMP 019",
                Scope = "Class",
                DueAt = LocalAt(anchor, 1, 17, 0),
                IsUrgent = true,
                IsCompleted = false,
                Notes = "Reserve a 15-minute group slot before 5:00 PM.",
                AuthorName = "Kavin Klien Quinto",
                AuthorRole = "Admin"
            },
            new CalendarTaskItem
            {
                Id = 2,
                Title = "Linear Algebra Simulation Lab 4",
                CourseCode = "MATH 018",
                Scope = "Class",
                DueAt = LocalAt(anchor, 3, 23, 59),
                IsCompleted = false,
                Notes = "Submit eigenvalues & eigenvectors simulation notebook.",
                AuthorName = "Maria Santos",
                AuthorRole = "Officer"
            },
            new CalendarTaskItem
            {
                Id = 3,
                Title = "Discrete Structures 2 Problem Set 5",
                CourseCode = "COMP 005",
                Scope = "Class",
                DueAt = LocalAt(anchor, 4, 23, 59),
                IsCompleted = false,
                Notes = "Upload PDF formatted as LastName_PS5.pdf.",
                AuthorName = "John Reyes",
                AuthorRole = "Officer"
            },
            new CalendarTaskItem
            {
                Id = 4,
                Title = "Ethics/Etika Reflection Paper",
                CourseCode = "GEED 008",
                Scope = "Class",
                DueAt = LocalAt(anchor, 5, 23, 59),
                IsCompleted = false,
                Notes = "500-word reflection paper with citations.",
                AuthorName = "Maria Santos",
                AuthorRole = "Officer"
            },

            // Pending personal tasks (owned by signed-in user)
            new CalendarTaskItem
            {
                Id = 5,
                Title = "Review OOP design patterns notes",
                CourseCode = "COMP 009",
                Scope = "Personal",
                DueAt = soonPersonal,
                IsCompleted = false,
                Notes = "Focus on interfaces, SOLID principles, and UML diagrams.",
                AuthorName = shell.FullName,
                AuthorRole = personalRole
            },
            new CalendarTaskItem
            {
                Id = 6,
                Title = "Review Karnaugh maps & flip-flops before finals",
                CourseCode = "COSC 201",
                Scope = "Personal",
                DueAt = LocalAt(anchor, 2, 20, 0),
                IsCompleted = false,
                Notes = "Practice JK and D flip-flop state tables.",
                AuthorName = shell.FullName,
                AuthorRole = personalRole
            },

            // 1 Missing (overdue unchecked) task so the Missing tab can be tested visually
            new CalendarTaskItem
            {
                Id = 7,
                Title = "Submit Lab 3 Circuit Diagram",
                CourseCode = "COSC 201",
                Scope = "Class",
                DueAt = LocalAt(anchor, -1, 23, 59),
                IsUrgent = true,
                IsCompleted = false,
                Notes = "Late submissions still accepted with instructor note.",
                AuthorName = "Maria Santos",
                AuthorRole = "Officer"
            },

            // Done (completed) items
            new CalendarTaskItem
            {
                Id = 8,
                Title = "Data Structures & Algorithms Repository Checklist",
                CourseCode = "COMP 006",
                Scope = "Class",
                DueAt = LocalAt(anchor, 6, 17, 0),
                IsCompleted = true,
                Notes = "README, setup steps, Big-O notes, and team contributions.",
                AuthorName = "Kavin Klien Quinto",
                AuthorRole = "Admin"
            },
            new CalendarTaskItem
            {
                Id = 9,
                Title = "Print BSCS 2-5 exam permit & verify rooms",
                CourseCode = "General",
                Scope = "Personal",
                DueAt = LocalAt(anchor, 2, 18, 0),
                IsCompleted = true,
                Notes = "Double-check exam schedule conflicts before Dec 20.",
                AuthorName = shell.FullName,
                AuthorRole = personalRole
            }
        };
    }

    /// <summary>
    /// Mock per-date schedule exceptions so Cancelled and Rescheduled states can be inspected immediately.
    /// MOCK DATA NOTE: Replace with ApplicationDbContext.ScheduleExceptions queries in Issue #15.
    /// </summary>
    public static List<ScheduleException> GetScheduleExceptions(DateTimeOffset? now = null)
    {
        var anchor = ManilaNow(now);
        return new()
        {
            // MOCK DATA: Thu Dec 17 COMP 006 cancelled due to weather advisory (past & future Thursdays untouched).
            new ScheduleException
            {
                Id = 901,
                ScheduleEntryId = 105,
                OriginalDate = "2026-12-17",
                Status = "Cancelled",
                Reason = "Weather advisory",
                UpdatedByUserName = "Kavin Klien Quinto",
                UpdatedAt = anchor.AddDays(-1)
            },
            // MOCK DATA: Sat Dec 19 COMP 005 shifted Online for that session only (other Saturdays stay F2F).
            new ScheduleException
            {
                Id = 902,
                ScheduleEntryId = 109,
                OriginalDate = "2026-12-19",
                Status = "Modified",
                NewDate = "2026-12-19",
                NewModality = "Online",
                NewLocation = "Google Meet (link in Announcements)",
                Reason = "Shifted online per exam week advisory",
                UpdatedByUserName = "Maria Santos",
                UpdatedAt = anchor.AddHours(-6)
            }
        };
    }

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

        var fallback = GetWeeklySchedule().First();
        return new NextUpItem
        {
            Label = "UPCOMING CLASS",
            Title = $"{fallback.CourseCode} — {fallback.CourseTitle}",
            When = $"{fallback.DayLabel} · {fallback.TimeSlot}",
            Room = fallback.Location,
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
