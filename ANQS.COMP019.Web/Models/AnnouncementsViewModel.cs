using System.ComponentModel.DataAnnotations;

namespace ANQS.COMP019.Web.Models;

/// <summary>
/// View model for the Announcements Board (Issues #11 / #13).
/// Reuses <see cref="UserRole"/> from DashboardViewModel.cs.
/// </summary>
public class AnnouncementsViewModel
{
    /// <summary>Fallback subject options used only by mock preview models.</summary>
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

    /// <summary>Available categories ("General" + active courses from KokuDb.Subjects) for Create/Edit.</summary>
    public IReadOnlyList<string> AvailableSubjects { get; set; } = ["General"];

    /// <summary>Subject filter pills ("All", "General", followed by visible course codes).</summary>
    public IReadOnlyList<string> FilterTags { get; set; } = ["All", "General"];

    public UserRole Role { get; set; } = UserRole.Student;

    public string CurrentUserId { get; set; } = string.Empty;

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

    public string AuthorId { get; set; } = string.Empty;

    public string AuthorName { get; set; } = string.Empty;

    /// <summary>"Admin" or "Officer".</summary>
    public string AuthorRole { get; set; } = "Officer";

    public DateTimeOffset PostedAt { get; set; }

    /// <summary>
    /// Optional auto-expiry timestamp (maps to Announcement.AnnouncementExpiration in EF Core).
    /// When past due, the post is soft-hidden from Students and active feeds but stays reviewable for Admin/Officer.
    /// </summary>
    public DateTimeOffset? ExpiresAt { get; set; }

    /// <summary>Server-computed permission flag indicating whether the current viewer can Pin/Edit/Delete this item.</summary>
    public bool CanManage { get; set; }

    public bool IsExpired(DateTimeOffset now) => ExpiresAt.HasValue && ExpiresAt.Value <= now;
}

public sealed class AnnouncementModalsViewModel
{
    public bool CanManage { get; init; }
    public IReadOnlyList<string> Subjects { get; init; } = ["General"];
}

public sealed class AnnouncementInputModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Title is required.")]
    [StringLength(150, ErrorMessage = "Title must be 150 characters or fewer.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Category / Subject is required.")]
    [MaxLength(20)]
    public string Tag { get; set; } = "General";

    [Required(ErrorMessage = "Content is required.")]
    [StringLength(4000, ErrorMessage = "Content must be 4000 characters or fewer.")]
    public string Body { get; set; } = string.Empty;

    [RegularExpression("^(Normal|Urgent)$", ErrorMessage = "Priority must be Normal or Urgent.")]
    public string Priority { get; set; } = "Normal";

    public bool IsPinned { get; set; }

    /// <summary>Optional expiration timestamp (ISO-8601 UTC from AJAX or Asia/Manila datetime-local string).</summary>
    public string? ExpiresAt { get; set; }
}
