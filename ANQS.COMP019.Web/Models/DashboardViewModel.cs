namespace ANQS.COMP019.Web.Models;

public enum UserRole { Admin, Officer, Student }

/// <summary>Everything the shared shell (_Layout) needs about the signed-in user. Mock data until Identity is wired.</summary>
public sealed class UserShell
{
    public string FullName { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string StudentNumber { get; init; } = string.Empty;
    public UserRole Role { get; init; } = UserRole.Student;
    public int PendingApprovals { get; init; }
    public int AnnouncementBadge { get; init; }

    public string RoleLabel => Role switch
    {
        UserRole.Admin => "Admin",
        UserRole.Officer => "Class Officer",
        _ => "Student"
    };

    public string RoleCss => Role.ToString().ToLowerInvariant();
    public bool IsAdmin => Role == UserRole.Admin;
    public bool IsOfficer => Role == UserRole.Officer;
    public bool IsStudent => Role == UserRole.Student;
    public bool CanManage => Role is UserRole.Admin or UserRole.Officer;

    public string Initials
    {
        get
        {
            var parts = FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 0) return "?";
            if (parts.Length == 1) return parts[0][0].ToString().ToUpperInvariant();
            return $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant();
        }
    }

    public static UserShell ForRole(UserRole role)
    {
        var (fullName, firstName, studentNumber) = role switch
        {
            UserRole.Admin => ("Kavin Klien Quinto", "Kavin", "2025-01037-MN-0"),
            UserRole.Officer => ("Maria Santos", "Maria", "2025-00912-MN-0"),
            _ => ("Patricia Anne Lim", "Patricia", "2025-01120-MN-0")
        };

        return new()
        {
            FullName = fullName,
            FirstName = firstName,
            StudentNumber = studentNumber,
            Role = role,
            PendingApprovals = role == UserRole.Admin ? 3 : 0,
            AnnouncementBadge = AnnouncementSeedStore.GetActiveCount(DateTimeOffset.Now)
        };
    }
}

public sealed class NextUpItem
{
    public string Label { get; init; } = "UPCOMING CLASS";
    public string Title { get; init; } = string.Empty;
    /// <summary>Contextual date and time, e.g. "Fri, Dec 18 · 4:00 PM – 9:00 PM".</summary>
    public string When { get; init; } = string.Empty;
    public string Room { get; init; } = string.Empty;
    public string DetailsUrl { get; init; } = "/Calendar";
}

public sealed class DeadlineItem
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string CourseCode { get; init; } = string.Empty;
    /// <summary>Colored urgency pill text, e.g. "Due Tomorrow".</summary>
    public string DueLabel { get; init; } = string.Empty;
    /// <summary>Exact date and time shown beside the clock icon, e.g. "Sat, Dec 19 · 5:00 PM". Never repeat <see cref="DueLabel"/>.</summary>
    public string DueDetail { get; init; } = string.Empty;
    /// <summary>"soon" (amber) or "week" (blue).</summary>
    public string Tone { get; init; } = "week";
    public bool IsDone { get; init; }
}

public sealed class ScheduleItem
{
    public string CourseCode { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string TimeSlot { get; init; } = string.Empty;
    public string Room { get; init; } = string.Empty;
    /// <summary>"F2F" or "Online".</summary>
    public string Modality { get; init; } = "F2F";
    public string Instructor { get; init; } = string.Empty;
}

public sealed class DashboardViewModel
{
    public UserShell Shell { get; init; } = UserShell.ForRole(UserRole.Student);
    public string CurrentUserId { get; init; } = string.Empty;
    public NextUpItem NextUp { get; init; } = new();

    public IReadOnlyList<string> SubjectFilters { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> ModalSubjects { get; init; } = ["General"];
    public IReadOnlyList<AnnouncementBoardItem> Announcements { get; init; } = Array.Empty<AnnouncementBoardItem>();
    public IReadOnlyList<DeadlineItem> Deadlines { get; init; } = Array.Empty<DeadlineItem>();
    public IReadOnlyList<ScheduleItem> Schedule { get; init; } = Array.Empty<ScheduleItem>();

    public int CompletedTaskCount { get; init; }
    public string EnrollmentStatus { get; init; } = "Regular";
    /// <summary>The course codes this user is enrolled in (shown in the Enrollment Standing modal).</summary>
    public IReadOnlyList<string> EnrolledSubjects { get; init; } = Array.Empty<string>();
    public int EnrolledSubjectCount { get; init; }
    public int TotalSubjectCount { get; init; }

    public int PinnedCount => Announcements.Count(a => a.IsPinned);
    public int UrgentCount => Announcements.Count(a => a.IsUrgent);
    public int PendingTaskCount => Deadlines.Count(d => !d.IsDone);
    public int DoneTaskCount => Deadlines.Count(d => d.IsDone);

    private static readonly IReadOnlyList<string> MockSubjects =
    [
        "COMP 005", "COMP 006", "COMP 009", "COMP 019",
        "COSC 201", "MATH 018", "GEED 008", "PATHFIT 003"
    ];

    /// <summary>
    /// Mock dashboard data until the database is wired. Announcements come from <see cref="AnnouncementSeedStore"/>
    /// so Dashboard, Announcements Board, and the sidebar badge share one source of truth.
    /// Dates are anchored to Friday, December 18, 2026 so no upcoming deadline appears in the past.
    /// </summary>
    public static DashboardViewModel CreateMock(UserShell shell, DateTimeOffset? now = null) => new()
    {
        Shell = shell,
        SubjectFilters = AnnouncementsViewModel.Subjects,
        CompletedTaskCount = 5,
        EnrollmentStatus = "Regular",
        EnrolledSubjects = MockSubjects,
        EnrolledSubjectCount = MockSubjects.Count,
        TotalSubjectCount = MockSubjects.Count,

        NextUp = new NextUpItem
        {
            Label = "UPCOMING CLASS",
            Title = "COMP 019 — Applications Development",
            When = "Fri, Dec 18 · 4:00 PM – 9:00 PM",
            Room = "Room E405",
            DetailsUrl = "/Calendar"
        },

        Announcements = AnnouncementSeedStore.GetActive(now ?? DateTimeOffset.Now),

        Deadlines = new List<DeadlineItem>
        {
            new() { Id = 1, Title = "ANQS Project Demo Sign-up", CourseCode = "COMP 019",
                    DueLabel = "Due Tomorrow", DueDetail = "Sat, Dec 19 · 5:00 PM", Tone = "soon" },
            new() { Id = 2, Title = "Linear Algebra Simulation Lab 4", CourseCode = "MATH 018",
                    DueLabel = "Due Mon", DueDetail = "Mon, Dec 21 · 11:59 PM", Tone = "week" },
            new() { Id = 3, Title = "Discrete Structures 2 Problem Set 5", CourseCode = "COMP 005",
                    DueLabel = "Due Tue", DueDetail = "Tue, Dec 22 · 11:59 PM", Tone = "week" }
        },

        Schedule = new List<ScheduleItem>
        {
            new() { CourseCode = "MATH 018", Title = "Linear Algebra with Simulation Software", TimeSlot = "8:00 AM – 10:00 AM", Room = "Room E301", Modality = "F2F", Instructor = "Prof. L. Mendoza" },
            new() { CourseCode = "COSC 201", Title = "Logic Design & Digital Computer Circuits", TimeSlot = "1:00 PM – 3:00 PM", Room = "Google Meet", Modality = "Online", Instructor = "Prof. R. Villanueva" },
            new() { CourseCode = "COMP 019", Title = "Applications Development", TimeSlot = "4:00 PM – 9:00 PM", Room = "Room E405", Modality = "F2F", Instructor = "Prof. Y. Esparrago" }
        }
    };
}
