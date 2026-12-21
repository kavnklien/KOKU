namespace ANQS.COMP019.Web.Models;

public enum MemberStatus { Pending, Approved }

/// <summary>One person in the section roster. Mock data until KokuDb / UserManager is wired.</summary>
public sealed record RosterMember
{
    public string Id { get; init; } = string.Empty;

    /// <summary>Given name(s), e.g. "Juan Miguel". Never split a full name by spaces: store the parts separately.</summary>
    public string FirstName { get; init; } = string.Empty;
    /// <summary>Surname exactly as on the class list, including compound surnames, e.g. "Dela Cruz".</summary>
    public string LastName { get; init; } = string.Empty;
    // TODO: V2 / wire if added to ApplicationUser. Do NOT add a required input to RegisterViewModel for this.
    public string? MiddleName { get; init; }

    /// <summary>Blank for Officer views (RA 10173): the server never sends it to them.</summary>
    public string StudentNumber { get; init; } = string.Empty;
    public UserRole Role { get; init; } = UserRole.Student;
    public string? OfficerPosition { get; init; }
    public MemberStatus Status { get; init; } = MemberStatus.Approved;
    /// <summary>"Regular" or "Irregular".</summary>
    public string EnrollmentStatus { get; init; } = "Regular";
    public IReadOnlyList<string> Subjects { get; init; } = Array.Empty<string>();
    public string RequestedAt { get; init; } = string.Empty;
    /// <summary>Used to keep the pending queue oldest-request-first (FIFO).</summary>
    public DateTime? RequestedOn { get; init; }

    /// <summary>True for the signed-in user's own row. Drives the "You" highlight; never infer it from Role.</summary>
    public bool IsCurrentUser { get; init; }

    public bool IsPending => Status == MemberStatus.Pending;
    public bool IsIrregular => string.Equals(EnrollmentStatus, "Irregular", StringComparison.OrdinalIgnoreCase);
    public string RoleCss => Role.ToString().ToLowerInvariant();
    public string StandingCss => IsIrregular ? "irregular" : "regular";

    public string RoleLabel => Role switch
    {
        UserRole.Admin => "Admin",
        UserRole.Officer => !string.IsNullOrWhiteSpace(OfficerPosition) ? OfficerPosition : "Class Officer",
        _ => "Student"
    };

    /// <summary>Given names including the middle name when we have one, e.g. "Juan Miguel".</summary>
    public string GivenNames => string.IsNullOrWhiteSpace(MiddleName) ? FirstName : $"{FirstName} {MiddleName}".Trim();

    /// <summary>Natural order for toasts, modals and screen readers, e.g. "Juan Miguel Dela Cruz".</summary>
    public string FullName => $"{GivenNames} {LastName}".Trim();

    /// <summary>Upper-cased surname for the "DELA CRUZ, Juan Miguel" list display.</summary>
    public string LastNameUpper => LastName.ToUpperInvariant();

    /// <summary>Lowercased text the page search matches against: natural order, list order, and student number.</summary>
    public string SearchKey => $"{FullName} {LastName}, {GivenNames} {StudentNumber}".Trim().ToLowerInvariant();

    /// <summary>First letter of the first name + first letter of the surname, e.g. "JD".</summary>
    public string Initials
    {
        get
        {
            var f = FirstName.Trim();
            var l = LastName.Trim();
            if (f.Length == 0 && l.Length == 0) return "?";
            if (l.Length == 0) return f[0].ToString().ToUpperInvariant();
            if (f.Length == 0) return l[0].ToString().ToUpperInvariant();
            return $"{f[0]}{l[0]}".ToUpperInvariant();
        }
    }
}

public sealed record RosterSubjectOption(
    string CourseCode,
    string CourseTitle,
    int EnrolledCount);

public sealed record PendingStudentNumberRequest(
    string UserId,
    string FullName,
    string Initials,
    string CurrentStudentNumber,
    string RequestedStudentNumber,
    string RequestedAt);

/// <summary>Admin-only metadata for a queued password change request (never contains a password or hash).</summary>
public sealed record PendingPasswordChangeRequest(
    string UserId,
    string FullName,
    string Initials,
    string StudentNumber,
    string RequestedAt);

/// <summary>Admin-only metadata for a queued course/standing change request.</summary>
public sealed record PendingEnrollmentChangeRequest(
    string UserId,
    string FullName,
    string Initials,
    string StudentNumber,
    string CurrentStanding,
    string RequestedStanding,
    IReadOnlyList<string> RequestedCourses,
    string RequestedAt);

public sealed class RosterViewModel
{
    public static readonly IReadOnlyList<string> ValidFilters = new[] { "all", "pending", "approved", "officers", "irregular" };

    public static readonly IReadOnlyList<string> OfficerPositions =
    [
        "Class Officer",
        "Vice President",
        "Secretary",
        "Treasurer",
        "Auditor",
        "Project Manager",
        "Creatives Head",
        "Social Media Manager",
        "KOKU Developer"
    ];

    public UserShell Shell { get; init; } = UserShell.ForRole(UserRole.Student);
    public IReadOnlyList<RosterMember> Members { get; init; } = Array.Empty<RosterMember>();
    public IReadOnlyList<RosterSubjectOption> SubjectOptions { get; init; } = Array.Empty<RosterSubjectOption>();
    public IReadOnlyList<PendingStudentNumberRequest> PendingStudentNumberChanges { get; init; } = Array.Empty<PendingStudentNumberRequest>();
    public IReadOnlyList<PendingPasswordChangeRequest> PendingPasswordChanges { get; init; } = Array.Empty<PendingPasswordChangeRequest>();
    public IReadOnlyList<PendingEnrollmentChangeRequest> PendingEnrollmentChanges { get; init; } = Array.Empty<PendingEnrollmentChangeRequest>();
    /// <summary>One of <see cref="ValidFilters"/>. Comes from /Roster?filter=pending.</summary>
    public string InitialFilter { get; init; } = "all";

    public bool IsAdmin => Shell.Role == UserRole.Admin;

    public int PendingCount => Members.Count(m => m.IsPending);
    public int TotalPendingCount => PendingCount + PendingStudentNumberChanges.Count + PendingPasswordChanges.Count + PendingEnrollmentChanges.Count;
    public int ApprovedCount => Members.Count(m => !m.IsPending);
    public int OfficerCount => Members.Count(m => !m.IsPending && m.Role == UserRole.Officer);

    private static readonly IReadOnlyList<string> MockSubjects =
    [
        "COMP 005", "COMP 006", "COMP 009", "COMP 019",
        "COSC 201", "MATH 018", "GEED 008", "PATHFIT 003"
    ];

    /// <summary>
    /// Mock roster until the database is wired. Officers get a redacted copy: no pending requests and no
    /// student numbers (RA 10173 data minimization), so the data is never sent to the browser at all.
    /// </summary>
    public static RosterViewModel CreateMock(UserShell shell, string? filter)
    {
        var all = MockSubjects;

        var members = new List<RosterMember>
        {
            // ---- Pending registrations ----
            new() { Id = "101", FirstName = "Juan Miguel", LastName = "Dela Cruz", StudentNumber = "0000-00101-MN-0", Status = MemberStatus.Pending,
                    EnrollmentStatus = "Regular", Subjects = all,
                    RequestedAt = "Dec 6, 2026 · 9:12 AM", RequestedOn = new DateTime(2026, 12, 6, 9, 12, 0) },
            new() { Id = "102", FirstName = "Angela Mae", LastName = "Reyes", StudentNumber = "0000-00102-MN-0", Status = MemberStatus.Pending,
                    EnrollmentStatus = "Irregular", Subjects = new[] { "COMP 019", "COSC 201", "MATH 018" },
                    RequestedAt = "Dec 5, 2026 · 7:48 PM", RequestedOn = new DateTime(2026, 12, 5, 19, 48, 0) },
            new() { Id = "103", FirstName = "Mark Anthony", LastName = "Santos", StudentNumber = "0000-00103-MN-0", Status = MemberStatus.Pending,
                    EnrollmentStatus = "Irregular", Subjects = new[] { "COMP 005", "COMP 006", "GEED 008", "PATHFIT 003" },
                    RequestedAt = "Dec 5, 2026 · 2:30 PM", RequestedOn = new DateTime(2026, 12, 5, 14, 30, 0) },

            // ---- Approved members ----
            new() { Id = "1", FirstName = "Sample", LastName = "Student", StudentNumber = "0000-00000-MN-0", Role = UserRole.Admin, EnrollmentStatus = "Regular", Subjects = all },
            new() { Id = "2", FirstName = "Maria", LastName = "Santos", StudentNumber = "0000-00001-MN-0", Role = UserRole.Officer, EnrollmentStatus = "Regular", Subjects = all },
            new() { Id = "3", FirstName = "John", LastName = "Reyes", StudentNumber = "0000-00003-MN-0", Role = UserRole.Officer, EnrollmentStatus = "Regular", Subjects = all },
            new() { Id = "4", FirstName = "Patricia Anne", LastName = "Lim", StudentNumber = "0000-00002-MN-0", EnrollmentStatus = "Regular", Subjects = all },
            new() { Id = "5", FirstName = "Carlo Gabriel", LastName = "Mendoza", StudentNumber = "0000-00005-MN-0", EnrollmentStatus = "Irregular",
                    Subjects = new[] { "COMP 019", "COSC 201", "MATH 018", "GEED 008" } },
            new() { Id = "6", FirstName = "Bianca Nicole", LastName = "Torres", StudentNumber = "0000-00006-MN-0", EnrollmentStatus = "Regular", Subjects = all },
            new() { Id = "7", FirstName = "Rafael", LastName = "Villanueva", StudentNumber = "0000-00007-MN-0", EnrollmentStatus = "Irregular",
                    Subjects = new[] { "COMP 005", "COMP 006" } },
            new() { Id = "8", FirstName = "Sofia Isabel", LastName = "Cruz", StudentNumber = "0000-00008-MN-0", EnrollmentStatus = "Regular", Subjects = all },
            new() { Id = "9", FirstName = "Daniel Joseph", LastName = "Ramos", StudentNumber = "0000-00009-MN-0", EnrollmentStatus = "Regular", Subjects = all }
        };

        // Must run BEFORE redaction, which blanks student numbers.
        // TODO: when wiring UserManager, compare m.Id with the signed-in user's id instead of the student number.
        members = members
            .Select(m => m with { IsCurrentUser = !string.IsNullOrEmpty(m.StudentNumber) && m.StudentNumber == shell.StudentNumber })
            .ToList();

        if (shell.Role != UserRole.Admin)
        {
            members = members
                .Where(m => !m.IsPending)
                .Select(m => m with { StudentNumber = string.Empty, RequestedAt = string.Empty, RequestedOn = null })
                .ToList();
        }

        var requested = (filter ?? "all").Trim().ToLowerInvariant();
        if (!ValidFilters.Contains(requested)) requested = "all";
        // Officers have no pending queue or approved-only tab.
        if (shell.Role != UserRole.Admin && (requested is "pending" or "approved")) requested = "all";

        return new RosterViewModel { Shell = shell, Members = members, InitialFilter = requested };
    }
}