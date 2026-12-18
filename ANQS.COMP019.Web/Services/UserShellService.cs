using System.Security.Claims;
using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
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

        // Mirror AdminService.GetRosterAsync: exclude REJECTED and REMOVED accounts; count only true pending requests.
        var pendingApprovals = role == UserRole.Admin
            ? await dbContext.Users.CountAsync(
                u => u.AccountStatus != "REMOVED" &&
                     u.AccountStatus != "REJECTED" &&
                     (!u.IsApproved || u.AccountStatus != "ACTIVE"))
            : 0;

        var nowUtc = KokuTime.UtcNow(timeProvider);
        int activeAnnouncements;
        if (role == UserRole.Student)
        {
            var enrolledCodes = await dbContext.StudentSubjects
                .AsNoTracking()
                .Where(ss => ss.UserId == user.Id)
                .Select(ss => ss.CourseCode)
                .ToListAsync();

            activeAnnouncements = await dbContext.Announcements.CountAsync(
                a => (a.AnnouncementExpiration == null || a.AnnouncementExpiration > nowUtc) &&
                     (a.CourseCode == null || enrolledCodes.Contains(a.CourseCode)));
        }
        else
        {
            activeAnnouncements = await dbContext.Announcements.CountAsync(
                a => a.AnnouncementExpiration == null || a.AnnouncementExpiration > nowUtc);
        }

        return new UserShell
        {
            FullName = $"{user.FirstName} {user.LastName}".Trim(),
            FirstName = user.FirstName,
            StudentNumber = user.StudentID,
            Role = role,
            PendingApprovals = pendingApprovals,
            AnnouncementBadge = activeAnnouncements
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
