using System.Security.Claims;
using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
using ANQS.COMP019.Web.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ANQS.COMP019.Web.Services;

/// <summary>
/// Loads real user profile, role, and badge counts for the shared _Layout shell.
/// </summary>
public sealed class UserShellService(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    TimeProvider timeProvider) : IUserShellService
{
    public async Task<UserShell> BuildShellAsync(ClaimsPrincipal principal, UserRole? roleOverride = null)
    {
        var user = await userManager.GetUserAsync(principal);
        if (user is null)
        {
            return new UserShell
            {
                FullName = "Guest",
                FirstName = "Guest",
                StudentNumber = string.Empty,
                Role = roleOverride ?? UserRole.Student
            };
        }

        var roles = await userManager.GetRolesAsync(user);
        var role = roleOverride ?? ResolveUserRole(roles);

        // Mirror AdminService.GetRosterAsync: exclude REJECTED and REMOVED accounts; count true pending requests.
        var pendingAccountApprovals = role == UserRole.Admin
            ? await dbContext.Users.CountAsync(
                u => u.AccountStatus != "REMOVED" &&
                     u.AccountStatus != "REJECTED" &&
                     (!u.IsApproved || u.AccountStatus != "ACTIVE"))
            : 0;

        var pendingStudentNumberChanges = role == UserRole.Admin
            ? await dbContext.Users.CountAsync(
                u => u.IsApproved &&
                     u.AccountStatus == "ACTIVE" &&
                     u.PendingStudentNumber != null)
            : 0;

        var pendingPasswordChanges = role == UserRole.Admin
            ? await dbContext.Users.CountAsync(
                u => u.IsApproved &&
                     u.AccountStatus == "ACTIVE" &&
                     u.PendingPasswordHash != null)
            : 0;

        var pendingApprovals = pendingAccountApprovals + pendingStudentNumberChanges + pendingPasswordChanges;

        var nowUtc = KokuTime.UtcNow(timeProvider);
        IQueryable<Announcement> visibleAnnouncementsQuery = dbContext.Announcements
            .AsNoTracking()
            .Where(a => a.AnnouncementExpiration == null || a.AnnouncementExpiration > nowUtc);

        if (role == UserRole.Student)
        {
            var enrolledCodes = await dbContext.StudentSubjects
                .AsNoTracking()
                .Where(ss => ss.UserId == user.Id)
                .Select(ss => ss.CourseCode)
                .ToListAsync();

            visibleAnnouncementsQuery = visibleAnnouncementsQuery
                .Where(a => a.CourseCode == null || enrolledCodes.Contains(a.CourseCode));
        }

        var activeAnnouncements = await visibleAnnouncementsQuery.CountAsync();

        var notifications = new List<ShellNotificationItem>();

        if (role == UserRole.Admin && pendingAccountApprovals > 0)
        {
            notifications.Add(new ShellNotificationItem(
                Title: pendingAccountApprovals == 1
                    ? "1 pending account approval"
                    : $"{pendingAccountApprovals} pending account approvals",
                Subtitle: "Review new registration requests in Section Roster",
                Url: "/Roster?filter=pending",
                Tone: "alert"));
        }

        if (role == UserRole.Admin && pendingStudentNumberChanges > 0)
        {
            notifications.Add(new ShellNotificationItem(
                Title: pendingStudentNumberChanges == 1
                    ? "1 pending student number change"
                    : $"{pendingStudentNumberChanges} pending student number changes",
                Subtitle: "Review Student Number requests in Section Roster",
                Url: "/Roster",
                Tone: "alert"));
        }

        if (role == UserRole.Admin && pendingPasswordChanges > 0)
        {
            notifications.Add(new ShellNotificationItem(
                Title: pendingPasswordChanges == 1
                    ? "1 pending password change"
                    : $"{pendingPasswordChanges} pending password changes",
                Subtitle: "Review password change requests in Section Roster",
                Url: "/Roster",
                Tone: "alert"));
        }

        var recentAnnouncements = await visibleAnnouncementsQuery
            .OrderByDescending(a => a.CreatedAt)
            .Take(3)
            .Select(a => new
            {
                a.Title,
                a.CourseCode,
                a.CreatedAt,
                a.UrgencyLevel
            })
            .ToListAsync();

        foreach (var ann in recentAnnouncements)
        {
            var tag = string.IsNullOrWhiteSpace(ann.CourseCode) ? "General" : ann.CourseCode;
            var posted = KokuTime.ToManila(ann.CreatedAt).ToString("MMM d");
            notifications.Add(new ShellNotificationItem(
                Title: ann.Title,
                Subtitle: $"Announcement · {tag} · {posted}",
                Url: "/Announcements",
                Tone: ann.UrgencyLevel == UrgencyLevel.Urgent ? "alert" : "teal"));
        }

        var activeTasks = await dbContext.ToDos
            .AsNoTracking()
            .Include(t => t.Calendar)
            .Where(t =>
                t.UserId == user.Id &&
                t.Status != ToDoStatus.Completed &&
                (t.CalendarID == null || (t.Calendar != null && !t.Calendar.IsArchived)))
            .OrderBy(t => t.Calendar == null || t.Calendar.Deadline == null ? DateTime.MaxValue : t.Calendar.Deadline)
            .ThenBy(t => t.ToDoID)
            .Take(3)
            .ToListAsync();

        foreach (var task in activeTasks)
        {
            var title = task.Calendar?.Title ?? task.CustomTitle ?? "Assigned task";
            var deadline = task.Calendar?.Deadline;
            var effective = ToDoStatusRules.GetEffectiveStatus(task.Status, deadline, nowUtc);
            var tag = task.Calendar?.CourseCode ?? "Personal";
            var subtitle = deadline is DateTime dueUtc
                ? $"{(effective == ToDoStatus.Missing ? "Missing" : "Due")} · {tag} · {KokuTime.ToManila(dueUtc):MMM d, h:mm tt}"
                : $"Task · {tag}";

            notifications.Add(new ShellNotificationItem(
                Title: title,
                Subtitle: subtitle,
                Url: "/Calendar",
                Tone: effective == ToDoStatus.Missing ? "alert" : "neutral"));
        }

        return new UserShell
        {
            FullName = $"{user.FirstName} {user.LastName}".Trim(),
            FirstName = user.FirstName,
            StudentNumber = user.StudentID,
            Role = role,
            PendingApprovals = pendingApprovals,
            AnnouncementBadge = activeAnnouncements,
            Notifications = notifications
        };
    }

    private static UserRole ResolveUserRole(IList<string> roles)
    {
        if (roles.Contains(Roles.Admin, StringComparer.OrdinalIgnoreCase))
        {
            return UserRole.Admin;
        }

        if (roles.Contains(Roles.Officer, StringComparer.OrdinalIgnoreCase))
        {
            return UserRole.Officer;
        }

        return UserRole.Student;
    }
}
