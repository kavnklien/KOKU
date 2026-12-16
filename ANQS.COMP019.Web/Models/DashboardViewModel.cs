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

    public static UserShell ForRole(UserRole role) => new()
    {
        FullName = "Kavin Klien Quinto",
        FirstName = "Kavin",
        StudentNumber = "2025-01037-MN-0",
        Role = role,
        PendingApprovals = role == UserRole.Admin ? 3 : 0,
        AnnouncementBadge = 4
    };
}

public sealed class NextUpItem
{
    public string Label { get; init; } = "UPCOMING CLASS";
    public string Title { get; init; } = string.Empty;
    /// <summary>Contextual date and time, e.g. "Fri, Dec 11 · 4:00 PM – 9:00 PM".</summary>
    public string When { get; init; } = string.Empty;
    public string Room { get; init; } = string.Empty;
    public string DetailsUrl { get; init; } = "/Calendar";
}

public sealed class AnnouncementItem
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    /// <summary>Short preview shown on the card.</summary>
    public string Snippet { get; init; } = string.Empty;
    /// <summary>Full text shown in the detail modal. Falls back to <see cref="Snippet"/> when empty.</summary>
    public string FullText { get; init; } = string.Empty;
    public string CourseCode { get; init; } = string.Empty;
    public string Author { get; init; } = string.Empty;
    public string PostedAgo { get; init; } = string.Empty;
    /// <summary>Exact timestamp for the modal, e.g. "Dec 6, 2026 · 8:15 AM". Falls back to <see cref="PostedAgo"/>.</summary>
    public string PostedAt { get; init; } = string.Empty;
    /// <summary>Optional attachment file name (sample only until uploads exist).</summary>
    public string Attachment { get; init; } = string.Empty;
    /// <summary>Optional attachment URL. Empty means the sample link does nothing yet.</summary>
    public string AttachmentUrl { get; init; } = string.Empty;
    public bool IsPinned { get; init; }
    public bool IsUrgent { get; init; }
}

public sealed class DeadlineItem
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string CourseCode { get; init; } = string.Empty;
    /// <summary>Colored urgency pill text, e.g. "Due Tomorrow".</summary>
    public string DueLabel { get; init; } = string.Empty;
    /// <summary>Exact date and time shown beside the clock icon, e.g. "Mon, Dec 7 · 11:59 PM". Never repeat <see cref="DueLabel"/>.</summary>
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
    public NextUpItem NextUp { get; init; } = new();

    public IReadOnlyList<string> SubjectFilters { get; init; } = Array.Empty<string>();
    public IReadOnlyList<AnnouncementItem> Announcements { get; init; } = Array.Empty<AnnouncementItem>();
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
    /// Mock dashboard data until the database is wired. Sample "today" is Sunday, December 6, 2026:
    /// tomorrow is Mon Dec 7, Friday is Dec 11, and the following Monday is Dec 14.
    /// </summary>
    public static DashboardViewModel CreateMock(UserShell shell) => new()
    {
        Shell = shell,
        SubjectFilters = MockSubjects,
        CompletedTaskCount = 5,
        EnrollmentStatus = "Regular",
        EnrolledSubjects = MockSubjects,
        EnrolledSubjectCount = MockSubjects.Count,
        TotalSubjectCount = MockSubjects.Count,

        NextUp = new NextUpItem
        {
            Label = "UPCOMING CLASS",
            Title = "COMP 019 — Applications Development",
            When = "Fri, Dec 11 · 4:00 PM – 9:00 PM",
            Room = "Room E405",
            DetailsUrl = "/Calendar"
        },

        Announcements = new List<AnnouncementItem>
        {
            new()
            {
                Id = 1, Title = "Final project defense schedule posted", CourseCode = "COSC 201", IsPinned = true,
                Snippet = "Panel defenses run Dec 14–18. Check the schedule sheet for your group slot and bring a valid ID.",
                FullText = "The final project defense schedule is now posted. Panel defenses run from December 14 to 18, 2026.\n\nEach group has a 20-minute slot: 12 minutes for the presentation and demo, then 8 minutes of panel questions. Arrive at least 15 minutes before your slot, bring a valid ID, and have your demo running on a laptop before you enter.\n\nIf your group has a conflict, message the Class President before Wednesday, December 9 so slots can be swapped.",
                Author = "Kavin Quinto", PostedAgo = "2h ago", PostedAt = "Dec 6, 2026 · 8:15 AM",
                Attachment = "Defense_Schedule_BSCS2-5.pdf"
            },
            new()
            {
                Id = 2, Title = "Room change for Friday's lab", CourseCode = "COMP 019", IsUrgent = true,
                Snippet = "This Friday's COMP 019 session moves from E402 to E405 because of a maintenance schedule.",
                FullText = "This Friday's (December 11) COMP 019 session moves from Room E402 to Room E405 because of a maintenance schedule.\n\nThe time stays the same, 4:00 PM to 9:00 PM. Please pass this on to classmates who may not have seen the update.",
                Author = "Maria Santos", PostedAgo = "35 min ago", PostedAt = "Dec 6, 2026 · 9:40 AM"
            },
            new()
            {
                Id = 3, Title = "Case study guidelines and rubric", CourseCode = "COMP 019", IsPinned = true,
                Snippet = "Submit your case study as a single PDF. The rubric weighs analysis, design decisions, and documentation.",
                FullText = "Submit your case study as a single PDF named LastName_CaseStudy.pdf.\n\nThe rubric weighs analysis (40%), design decisions (35%), and documentation (25%). The deadline is Friday, December 11 at 5:00 PM. Late submissions are not accepted without prior approval.",
                Author = "Kavin Quinto", PostedAgo = "1 day ago", PostedAt = "Dec 5, 2026 · 4:30 PM",
                Attachment = "CaseStudy_Rubric.pdf"
            },
            new()
            {
                Id = 4, Title = "Quiz 3 coverage: limits and continuity", CourseCode = "MATH 018",
                Snippet = "Quiz 3 covers sections 2.1 to 2.5. A short consultation session is open on Thursday afternoon.",
                FullText = "Quiz 3 covers sections 2.1 to 2.5 (limits and continuity). Bring a scientific calculator and two sheets of yellow paper.\n\nA short consultation session is open on Thursday afternoon, December 10. Message the section group chat if you want a slot.",
                Author = "Maria Santos", PostedAgo = "1 day ago", PostedAt = "Dec 5, 2026 · 1:10 PM"
            },
            new()
            {
                Id = 5, Title = "Lab exercise 4: array manipulation", CourseCode = "COMP 005",
                Snippet = "Upload your .zip to the class drive before the deadline. Late submissions get a 10% deduction.",
                FullText = "Upload your project as a single .zip file to the class drive. The deadline is Monday, December 14 at 11:59 PM.\n\nLate submissions get a 10% deduction. Make sure your code compiles before zipping, since projects that fail to build are graded as incomplete.",
                Author = "John Reyes", PostedAgo = "2 days ago", PostedAt = "Dec 4, 2026 · 3:05 PM"
            },
            new()
            {
                Id = 6, Title = "Group project proposals", CourseCode = "COMP 006",
                Snippet = "Groups of four. Submit a one-page proposal with your problem statement and proposed tech stack.",
                FullText = "Form groups of four and submit a one-page proposal with your problem statement, target users, and proposed tech stack.\n\nOne member submits for the whole group. Proposals are reviewed in the order they arrive.",
                Author = "John Reyes", PostedAgo = "3 days ago", PostedAt = "Dec 3, 2026 · 10:20 AM"
            },
            new()
            {
                Id = 7, Title = "Reflection paper guidelines", CourseCode = "GEED 008",
                Snippet = "A 500-word reflection paper on the assigned reading. Double-spaced, 12 pt, with a short reference list.",
                FullText = "Write a 500-word reflection paper on the assigned reading. Use double spacing, 12 pt font, and include a short reference list.\n\nFocus on what changed in your thinking, not on summarizing the text.",
                Author = "Maria Santos", PostedAgo = "4 days ago", PostedAt = "Dec 2, 2026 · 2:45 PM"
            },
            new()
            {
                Id = 8, Title = "Physical fitness assessment", CourseCode = "PATHFIT 003",
                Snippet = "Wear the complete PE uniform. Bring water and a towel. Assessment starts promptly at 7:30 AM.",
                FullText = "Wear the complete PE uniform. Bring water and a towel. The assessment starts promptly at 7:30 AM, and latecomers will be rescheduled.\n\nLet the instructor know in advance if you have a medical concern.",
                Author = "Kavin Quinto", PostedAgo = "5 days ago", PostedAt = "Dec 1, 2026 · 9:00 AM"
            }
        },

        Deadlines = new List<DeadlineItem>
        {
            new() { Id = 1, Title = "MATH 018 Problem Set 4", CourseCode = "MATH 018",
                    DueLabel = "Due Tomorrow", DueDetail = "Mon, Dec 7 · 11:59 PM", Tone = "soon" },
            new() { Id = 2, Title = "Case study submission", CourseCode = "COMP 019",
                    DueLabel = "Due Fri", DueDetail = "Fri, Dec 11 · 5:00 PM", Tone = "week" },
            new() { Id = 3, Title = "Lab exercise 4", CourseCode = "COMP 005",
                    DueLabel = "Due Mon", DueDetail = "Mon, Dec 14 · 11:59 PM", Tone = "week" }
        },

        Schedule = new List<ScheduleItem>
        {
            new() { CourseCode = "MATH 018", Title = "Calculus I", TimeSlot = "8:00 AM – 10:00 AM", Room = "Room E301", Modality = "F2F", Instructor = "Prof. L. Mendoza" },
            new() { CourseCode = "COSC 201", Title = "Data Structures", TimeSlot = "1:00 PM – 3:00 PM", Room = "Google Meet", Modality = "Online", Instructor = "Prof. R. Villanueva" },
            new() { CourseCode = "COMP 019", Title = "Applications Development", TimeSlot = "4:00 PM – 9:00 PM", Room = "Room E405", Modality = "F2F", Instructor = "Prof. Y. Esparrago" }
        }
    };
}