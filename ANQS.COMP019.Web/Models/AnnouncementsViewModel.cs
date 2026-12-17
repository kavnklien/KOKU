namespace ANQS.COMP019.Web.Models;

/// <summary>
/// View model for the Announcements Board (Issue #13).
/// Reuses <see cref="UserRole"/> from DashboardViewModel.cs.
/// </summary>
public class AnnouncementsViewModel
{
    /// <summary>Category / subject options for the BSCS 2-5 section (General first).</summary>
    public static readonly IReadOnlyList<string> Subjects = new[]
    {
        "General",
        "COMP 005",
        "COMP 006",
        "COMP 009",
        "COMP 019",
        "COSC 201",
        "MATH 018",
        "GEED 008",
        "PATHFIT 003"
    };

    /// <summary>Subject filter pills: "All" followed by every subject.</summary>
    public IReadOnlyList<string> FilterTags { get; } =
        new[] { "All" }.Concat(Subjects).ToList();

    public UserRole Role { get; set; } = UserRole.Student;

    public string CurrentUserName { get; set; } = string.Empty;

    public string CurrentRoleLabel => Role.ToString();

    /// <summary>True for Admin and Officer: shows post / pin / edit / delete UI.</summary>
    public bool CanManage => Role is UserRole.Admin or UserRole.Officer;

    public List<AnnouncementBoardItem> Items { get; set; } = new();
}

public class AnnouncementBoardItem
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    /// <summary>"General" or a course code such as "COMP 019".</summary>
    public string Tag { get; set; } = "General";

    public bool IsPinned { get; set; }

    public bool IsUrgent { get; set; }

    public string AuthorName { get; set; } = string.Empty;

    /// <summary>"Admin" or "Officer".</summary>
    public string AuthorRole { get; set; } = "Officer";

    public DateTimeOffset PostedAt { get; set; }

    /// <summary>
    /// Optional auto-expiry timestamp (maps to Announcement.AnnouncementExpiration in EF Core).
    /// When past due, the post is soft-hidden from Students and active feeds but stays reviewable for Admin/Officer.
    /// </summary>
    public DateTimeOffset? ExpiresAt { get; set; }

    public bool IsExpired(DateTimeOffset now) => ExpiresAt.HasValue && ExpiresAt.Value <= now;
}
