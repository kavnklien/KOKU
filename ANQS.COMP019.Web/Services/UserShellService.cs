using System.Security.Claims;
using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
using ANQS.COMP019.Web.Models.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ANQS.COMP019.Web.Services;

/// <summary>
/// Loads real user profile, role, live badge counts, and read-state-aware notifications
/// for the shared _Layout shell.
/// </summary>
public sealed class UserShellService(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    TimeProvider timeProvider,
    IHttpContextAccessor? httpContextAccessor = null) : IUserShellService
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
        var pendingAccountIds = role == UserRole.Admin
            ? await dbContext.Users
                .AsNoTracking()
                .Where(u => u.AccountStatus != "REMOVED" &&
                            u.AccountStatus != "REJECTED" &&
                            (!u.IsApproved || u.AccountStatus != "ACTIVE"))
                .OrderBy(u => u.Id)
                .Select(u => u.Id)
                .ToListAsync()
            : [];
        var pendingAccountApprovals = pendingAccountIds.Count;

        var pendingSnRequests = role == UserRole.Admin
            ? await dbContext.Users
                .AsNoTracking()
                .Where(u => u.IsApproved &&
                            u.AccountStatus == "ACTIVE" &&
                            u.PendingStudentNumber != null)
                .OrderBy(u => u.Id)
                .Select(u => new
                {
                    u.Id,
                    u.PendingStudentNumber,
                    u.PendingStudentNumberRequestedAt
                })
                .ToListAsync()
            : [];
        var pendingStudentNumberChanges = pendingSnRequests.Count;

        var pendingPwRequests = role == UserRole.Admin
            ? await dbContext.Users
                .AsNoTracking()
                .Where(u => u.IsApproved &&
                            u.AccountStatus == "ACTIVE" &&
                            u.PendingPasswordHash != null)
                .OrderBy(u => u.Id)
                .Select(u => new
                {
                    u.Id,
                    u.PendingPasswordRequestedAt
                })
                .ToListAsync()
            : [];
        var pendingPasswordChanges = pendingPwRequests.Count;

        var pendingEnrollmentRequests = role == UserRole.Admin
            ? await (
                from t in dbContext.UserTokens.AsNoTracking()
                join u in dbContext.Users.AsNoTracking() on t.UserId equals u.Id
                where u.IsApproved &&
                      u.AccountStatus == "ACTIVE" &&
                      t.LoginProvider == EnrollmentChangeRequestStore.LoginProvider &&
                      t.Name == EnrollmentChangeRequestStore.TokenName &&
                      t.Value != null
                orderby t.UserId
                select new { t.UserId, t.Value })
                .ToListAsync()
            : [];
        var pendingEnrollmentChanges = pendingEnrollmentRequests.Count;

        var pendingApprovals =
            pendingAccountApprovals +
            pendingStudentNumberChanges +
            pendingPasswordChanges +
            pendingEnrollmentChanges;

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
            var acctKey = $"pending-acct:{pendingAccountApprovals}:{NotificationReadState.ShortHash(string.Join('|', pendingAccountIds))}";
            notifications.Add(new ShellNotificationItem(
                Title: pendingAccountApprovals == 1
                    ? "1 pending account approval"
                    : $"{pendingAccountApprovals} pending account approvals",
                Subtitle: "Review new registration requests in Section Roster",
                Url: "/Roster?filter=pending",
                Tone: "alert",
                EventKey: acctKey));
        }

        if (role == UserRole.Admin && pendingStudentNumberChanges > 0)
        {
            var snFingerprint = string.Join('|', pendingSnRequests.Select(x =>
                $"{x.Id}:{x.PendingStudentNumber}:{x.PendingStudentNumberRequestedAt?.UtcTicks ?? 0}"));
            var snKey = $"pending-sn:{pendingStudentNumberChanges}:{NotificationReadState.ShortHash(snFingerprint)}";
            notifications.Add(new ShellNotificationItem(
                Title: pendingStudentNumberChanges == 1
                    ? "1 pending student number change"
                    : $"{pendingStudentNumberChanges} pending student number changes",
                Subtitle: "Review Student Number requests in Section Roster",
                Url: "/Roster",
                Tone: "alert",
                EventKey: snKey));
        }

        if (role == UserRole.Admin && pendingPasswordChanges > 0)
        {
            var pwFingerprint = string.Join('|', pendingPwRequests.Select(x =>
                $"{x.Id}:{x.PendingPasswordRequestedAt?.UtcTicks ?? 0}"));
            var pwKey = $"pending-pw:{pendingPasswordChanges}:{NotificationReadState.ShortHash(pwFingerprint)}";
            notifications.Add(new ShellNotificationItem(
                Title: pendingPasswordChanges == 1
                    ? "1 pending password change"
                    : $"{pendingPasswordChanges} pending password changes",
                Subtitle: "Review password change requests in Section Roster",
                Url: "/Roster",
                Tone: "alert",
                EventKey: pwKey));
        }

        if (role == UserRole.Admin && pendingEnrollmentChanges > 0)
        {
            var enrollFingerprint = string.Join('|', pendingEnrollmentRequests.Select(x => $"{x.UserId}:{x.Value}"));
            var enrollKey = $"pending-enroll:{pendingEnrollmentChanges}:{NotificationReadState.ShortHash(enrollFingerprint)}";
            notifications.Add(new ShellNotificationItem(
                Title: pendingEnrollmentChanges == 1
                    ? "1 pending course/standing change"
                    : $"{pendingEnrollmentChanges} pending course/standing changes",
                Subtitle: "Review enrollment change requests in Section Roster",
                Url: "/Roster",
                Tone: "alert",
                EventKey: enrollKey));
        }

        var recentAnnouncements = await visibleAnnouncementsQuery
            .OrderByDescending(a => a.CreatedAt)
            .Take(3)
            .Select(a => new
            {
                a.AnnouncementID,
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
                Tone: ann.UrgencyLevel == UrgencyLevel.Urgent ? "alert" : "teal",
                EventKey: $"ann:{ann.AnnouncementID}:{ann.CreatedAt.Ticks}"));
        }

        // Align task visibility with ToDoService.GetMyTasksQuery (active account, personal, creator, general, or enrolled).
        var activeTasks = (user.IsApproved && user.AccountStatus == "ACTIVE")
            ? await dbContext.ToDos
                .AsNoTracking()
                .Include(t => t.Calendar)
                .Where(t =>
                    t.UserId == user.Id &&
                    t.Status != ToDoStatus.Completed &&
                    (t.CalendarID == null ||
                     (t.Calendar != null &&
                      !t.Calendar.IsArchived &&
                      (t.Calendar.Link == CalendarScheduleCodec.PersonalTaskLink ||
                       t.Calendar.UserId == user.Id ||
                       t.Calendar.CourseCode == null ||
                       dbContext.StudentSubjects.Any(ss =>
                           ss.UserId == user.Id &&
                           ss.CourseCode == t.Calendar.CourseCode)))))
                .OrderBy(t => t.Calendar == null || t.Calendar.Deadline == null ? DateTime.MaxValue : t.Calendar.Deadline)
                .ThenBy(t => t.ToDoID)
                .Take(3)
                .ToListAsync()
            : [];

        foreach (var task in activeTasks)
        {
            var title = task.Calendar?.Title ?? task.CustomTitle ?? "Assigned task";
            var deadline = task.Calendar?.Deadline;
            var effective = ToDoStatusRules.GetEffectiveStatus(task.Status, deadline, nowUtc);
            var tag = !string.IsNullOrWhiteSpace(task.Calendar?.CourseCode)
                ? task.Calendar!.CourseCode!
                : (CalendarScheduleCodec.IsPersonalTask(task.Calendar) || !task.CalendarID.HasValue ? "Personal" : "General");
            var subtitle = deadline is DateTime dueUtc
                ? $"{(effective == ToDoStatus.Missing ? "Missing" : "Due")} · {tag} · {KokuTime.ToManila(dueUtc):MMM d, h:mm tt}"
                : $"Task · {tag}";

            notifications.Add(new ShellNotificationItem(
                Title: title,
                Subtitle: subtitle,
                Url: "/Calendar",
                Tone: effective == ToDoStatus.Missing ? "alert" : "neutral",
                EventKey: $"todo:{task.ToDoID}:{(int)effective}:{deadline?.Ticks ?? 0}"));
        }

        var cookieName = NotificationReadState.GetCookieName(user.Id);
        var cookieValue = httpContextAccessor?.HttpContext?.Request.Cookies[cookieName];
        var seenKeys = NotificationReadState.ParseSeenKeys(cookieValue);
        var (resolvedNotifications, unreadCount) = NotificationReadState.ApplyReadState(notifications, seenKeys);

        return new UserShell
        {
            FullName = $"{user.FirstName} {user.LastName}".Trim(),
            FirstName = user.FirstName,
            StudentNumber = user.StudentID,
            Role = role,
            IsFirstLogin = AccountService.IsFirstLoginSession(user),
            PendingApprovals = pendingApprovals,
            AnnouncementBadge = activeAnnouncements,
            UnreadNotificationCount = unreadCount,
            Notifications = resolvedNotifications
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
