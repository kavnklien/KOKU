using System.Security.Cryptography;
using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ANQS.COMP019.Web.Services;

/// <summary>
/// Implements asynchronous Section Roster retrieval (with RA 10173 redaction for Officers) and Admin actions.
/// </summary>
public sealed class AdminService(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager) : IAdminService
{
    private const string UpperChars = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string LowerChars = "abcdefghijkmnopqrstuvwxyz";
    private const string DigitChars = "23456789";
    private const string SymbolChars = "@#$%&*!";
    private const string AllChars = UpperChars + LowerChars + DigitChars + SymbolChars;

    public async Task<RosterViewModel> GetRosterAsync(
        UserShell shell,
        string currentUserId,
        string? filter)
    {
        var users = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.AccountStatus != "REMOVED" && u.AccountStatus != "REJECTED")
            .OrderBy(u => u.LastName)
            .ThenBy(u => u.FirstName)
            .ToListAsync();

        var roleRows = await (
            from ur in dbContext.UserRoles.AsNoTracking()
            join r in dbContext.Roles.AsNoTracking() on ur.RoleId equals r.Id
            select new { ur.UserId, RoleName = r.Name })
            .ToListAsync();

        var rolesByUser = roleRows
            .Where(x => !string.IsNullOrEmpty(x.RoleName))
            .GroupBy(x => x.UserId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => x.RoleName!).ToList(),
                StringComparer.Ordinal);

        var subjectRows = await dbContext.StudentSubjects
            .AsNoTracking()
            .OrderBy(ss => ss.CourseCode)
            .Select(ss => new { ss.UserId, ss.CourseCode })
            .ToListAsync();

        var subjectsByUser = subjectRows
            .GroupBy(x => x.UserId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<string>)g.Select(x => x.CourseCode).ToList(),
                StringComparer.Ordinal);

        var isAdmin = shell.Role == UserRole.Admin;
        var members = new List<RosterMember>(users.Count);

        foreach (var user in users)
        {
            var userRoles = rolesByUser.GetValueOrDefault(user.Id) ?? [];
            var role = ResolveRole(userRoles);
            var isApproved = user.IsApproved &&
                             string.Equals(user.AccountStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase);

            // RA 10173 data minimization: Officers never receive pending accounts or Student IDs.
            if (!isAdmin && !isApproved)
            {
                continue;
            }

            var subjects = subjectsByUser.GetValueOrDefault(user.Id) ?? Array.Empty<string>();

            members.Add(new RosterMember
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                StudentNumber = isAdmin ? user.StudentID : string.Empty,
                Role = role,
                OfficerPosition = user.OfficerPosition,
                Status = isApproved ? MemberStatus.Approved : MemberStatus.Pending,
                EnrollmentStatus = string.IsNullOrWhiteSpace(user.EnrollmentStatus)
                    ? RegisterViewModel.Regular
                    : user.EnrollmentStatus,
                Subjects = subjects,
                IsCurrentUser = string.Equals(user.Id, currentUserId, StringComparison.Ordinal)
            });
        }

        var requested = (filter ?? "all").Trim().ToLowerInvariant();
        if (!RosterViewModel.ValidFilters.Contains(requested))
        {
            requested = "all";
        }

        if (!isAdmin && requested is "pending" or "approved")
        {
            requested = "all";
        }

        return new RosterViewModel
        {
            Shell = shell,
            Members = members,
            InitialFilter = requested
        };
    }

    public async Task<AdminActionResult> ApproveStudentAsync(string targetUserId, string actingAdminId)
    {
        if (string.IsNullOrWhiteSpace(targetUserId))
        {
            return new AdminActionResult(false, "Invalid user identifier.");
        }

        var user = await userManager.FindByIdAsync(targetUserId);
        if (user is null)
        {
            return new AdminActionResult(false, "User account was not found.");
        }

        if (user.IsApproved &&
            string.Equals(user.AccountStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase))
        {
            return new AdminActionResult(false, "This account is already approved.");
        }

        user.IsApproved = true;
        user.AccountStatus = "ACTIVE";

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return new AdminActionResult(
                false,
                string.Join(" ", updateResult.Errors.Select(e => e.Description)));
        }

        var roles = await userManager.GetRolesAsync(user);
        if (roles.Count == 0)
        {
            if (!await roleManager.RoleExistsAsync(Roles.Student))
            {
                await roleManager.CreateAsync(new IdentityRole(Roles.Student));
            }

            var roleResult = await userManager.AddToRoleAsync(user, Roles.Student);
            if (!roleResult.Succeeded)
            {
                return new AdminActionResult(
                    false,
                    string.Join(" ", roleResult.Errors.Select(e => e.Description)));
            }
        }

        return new AdminActionResult(true);
    }

    public async Task<AdminActionResult> RejectStudentAsync(string targetUserId, string actingAdminId)
    {
        if (string.IsNullOrWhiteSpace(targetUserId))
        {
            return new AdminActionResult(false, "Invalid user identifier.");
        }

        if (string.Equals(targetUserId, actingAdminId, StringComparison.Ordinal))
        {
            return new AdminActionResult(false, "You cannot reject your own account.");
        }

        var user = await userManager.FindByIdAsync(targetUserId);
        if (user is null)
        {
            return new AdminActionResult(false, "Registration request was not found.");
        }

        if (await userManager.IsInRoleAsync(user, Roles.Admin))
        {
            return new AdminActionResult(false, "Administrator accounts cannot be rejected.");
        }

        if (user.IsApproved &&
            string.Equals(user.AccountStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase))
        {
            return new AdminActionResult(false, "Approved accounts cannot be rejected.");
        }

        // StudentSubjects uses DeleteBehavior.NoAction; clear enrollments before deleting the pending user.
        var enrollments = await dbContext.StudentSubjects
            .Where(ss => ss.UserId == targetUserId)
            .ToListAsync();

        if (enrollments.Count > 0)
        {
            dbContext.StudentSubjects.RemoveRange(enrollments);
            await dbContext.SaveChangesAsync();
        }

        var deleteResult = await userManager.DeleteAsync(user);
        if (!deleteResult.Succeeded)
        {
            return new AdminActionResult(
                false,
                string.Join(" ", deleteResult.Errors.Select(e => e.Description)));
        }

        return new AdminActionResult(true);
    }

    public async Task<AdminActionResult> SetOfficerRoleAsync(
        string targetUserId,
        bool makeOfficer,
        string? officerPosition,
        string actingAdminId)
    {
        if (string.IsNullOrWhiteSpace(targetUserId))
        {
            return new AdminActionResult(false, "Invalid user identifier.");
        }

        if (string.Equals(targetUserId, actingAdminId, StringComparison.Ordinal))
        {
            return new AdminActionResult(false, "You cannot change your own role.");
        }

        var user = await userManager.FindByIdAsync(targetUserId);
        if (user is null)
        {
            return new AdminActionResult(false, "User account was not found.");
        }

        if (await userManager.IsInRoleAsync(user, Roles.Admin))
        {
            return new AdminActionResult(false, "Administrator roles cannot be modified here.");
        }

        if (!user.IsApproved ||
            !string.Equals(user.AccountStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase))
        {
            return new AdminActionResult(false, "Approve the account before changing its role.");
        }

        if (makeOfficer)
        {
            var trimmedPosition = string.IsNullOrWhiteSpace(officerPosition)
                ? null
                : officerPosition.Trim();

            if (trimmedPosition is not null && trimmedPosition.Length > 50)
            {
                return new AdminActionResult(false, "Officer position must be 50 characters or fewer.");
            }

            if (!await roleManager.RoleExistsAsync(Roles.Officer))
            {
                await roleManager.CreateAsync(new IdentityRole(Roles.Officer));
            }

            if (!await userManager.IsInRoleAsync(user, Roles.Officer))
            {
                var addOfficer = await userManager.AddToRoleAsync(user, Roles.Officer);
                if (!addOfficer.Succeeded)
                {
                    return new AdminActionResult(
                        false,
                        string.Join(" ", addOfficer.Errors.Select(e => e.Description)));
                }
            }

            if (await userManager.IsInRoleAsync(user, Roles.Student))
            {
                await userManager.RemoveFromRoleAsync(user, Roles.Student);
            }

            user.OfficerPosition = trimmedPosition ?? user.OfficerPosition;
        }
        else
        {
            if (await userManager.IsInRoleAsync(user, Roles.Officer))
            {
                var removeOfficer = await userManager.RemoveFromRoleAsync(user, Roles.Officer);
                if (!removeOfficer.Succeeded)
                {
                    return new AdminActionResult(
                        false,
                        string.Join(" ", removeOfficer.Errors.Select(e => e.Description)));
                }
            }

            if (!await roleManager.RoleExistsAsync(Roles.Student))
            {
                await roleManager.CreateAsync(new IdentityRole(Roles.Student));
            }

            if (!await userManager.IsInRoleAsync(user, Roles.Student))
            {
                await userManager.AddToRoleAsync(user, Roles.Student);
            }

            user.OfficerPosition = null;
        }

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return new AdminActionResult(
                false,
                string.Join(" ", updateResult.Errors.Select(e => e.Description)));
        }

        await userManager.UpdateSecurityStampAsync(user);
        return new AdminActionResult(true);
    }

    public async Task<TempPasswordResetResult> ResetTemporaryPasswordAsync(
        string targetUserId,
        string actingAdminId)
    {
        if (string.IsNullOrWhiteSpace(targetUserId))
        {
            return new TempPasswordResetResult(false, ErrorMessage: "Invalid user identifier.");
        }

        if (string.Equals(targetUserId, actingAdminId, StringComparison.Ordinal))
        {
            return new TempPasswordResetResult(
                false,
                ErrorMessage: "Use Change Password for your own account.");
        }

        var user = await userManager.FindByIdAsync(targetUserId);
        if (user is null)
        {
            return new TempPasswordResetResult(false, ErrorMessage: "User account was not found.");
        }

        if (await userManager.IsInRoleAsync(user, Roles.Admin))
        {
            return new TempPasswordResetResult(
                false,
                ErrorMessage: "Cannot issue a temporary password reset for an Administrator.");
        }

        if (!user.IsApproved ||
            !string.Equals(user.AccountStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase))
        {
            return new TempPasswordResetResult(
                false,
                ErrorMessage: "Approve the account before resetting its password.");
        }

        var tempPassword = GenerateTemporaryPassword();
        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var resetResult = await userManager.ResetPasswordAsync(user, token, tempPassword);

        if (!resetResult.Succeeded)
        {
            return new TempPasswordResetResult(
                false,
                ErrorMessage: string.Join(" ", resetResult.Errors.Select(e => e.Description)));
        }

        user.MustChangePassword = true;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return new TempPasswordResetResult(
                false,
                ErrorMessage: string.Join(" ", updateResult.Errors.Select(e => e.Description)));
        }

        await userManager.UpdateSecurityStampAsync(user);
        return new TempPasswordResetResult(true, TemporaryPassword: tempPassword);
    }

    private static string GenerateTemporaryPassword(int length = 12)
    {
        var chars = new char[length];
        chars[0] = UpperChars[RandomNumberGenerator.GetInt32(UpperChars.Length)];
        chars[1] = LowerChars[RandomNumberGenerator.GetInt32(LowerChars.Length)];
        chars[2] = DigitChars[RandomNumberGenerator.GetInt32(DigitChars.Length)];
        chars[3] = SymbolChars[RandomNumberGenerator.GetInt32(SymbolChars.Length)];

        for (var i = 4; i < length; i++)
        {
            chars[i] = AllChars[RandomNumberGenerator.GetInt32(AllChars.Length)];
        }

        for (var i = chars.Length - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }

        return new string(chars);
    }

    private static UserRole ResolveRole(IList<string> roles)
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
