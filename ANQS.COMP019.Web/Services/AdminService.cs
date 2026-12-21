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
        var enrollmentTokenByUser = isAdmin
            ? (await dbContext.UserTokens
                .AsNoTracking()
                .Where(t =>
                    t.LoginProvider == EnrollmentChangeRequestStore.LoginProvider &&
                    t.Name == EnrollmentChangeRequestStore.TokenName)
                .ToListAsync())
                .ToDictionary(t => t.UserId, t => t.Value, StringComparer.Ordinal)
            : new Dictionary<string, string?>(StringComparer.Ordinal);

        var members = new List<RosterMember>(users.Count);
        var approvedUserIds = new HashSet<string>(StringComparer.Ordinal);
        var pendingSnChanges = new List<(DateTimeOffset RequestedOrder, PendingStudentNumberRequest Request)>();
        var pendingPwChanges = new List<(DateTimeOffset RequestedOrder, PendingPasswordChangeRequest Request)>();
        var pendingEnrollmentChanges = new List<(DateTimeOffset RequestedOrder, PendingEnrollmentChangeRequest Request)>();

        foreach (var user in users)
        {
            var userRoles = rolesByUser.GetValueOrDefault(user.Id) ?? [];
            var role = ResolveRole(userRoles);
            var isApproved = user.IsApproved &&
                             string.Equals(user.AccountStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase);

            // RA 10173 data minimization: Officers never receive pending accounts or Student Numbers.
            if (!isAdmin && !isApproved)
            {
                continue;
            }

            if (isApproved)
            {
                approvedUserIds.Add(user.Id);
            }

            var subjects = subjectsByUser.GetValueOrDefault(user.Id) ?? Array.Empty<string>();

            var member = new RosterMember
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
            };

            members.Add(member);

            if (isAdmin && isApproved && !string.IsNullOrWhiteSpace(user.PendingStudentNumber))
            {
                var requestedAtDisplay = user.PendingStudentNumberRequestedAt is DateTimeOffset requestedUtc
                    ? KokuTime.ToManila(requestedUtc.UtcDateTime).ToString("MMM d, yyyy · h:mm tt")
                    : "Pending review";

                pendingSnChanges.Add((
                    user.PendingStudentNumberRequestedAt ?? DateTimeOffset.MinValue,
                    new PendingStudentNumberRequest(
                        UserId: user.Id,
                        FullName: member.FullName,
                        Initials: member.Initials,
                        CurrentStudentNumber: user.StudentID,
                        RequestedStudentNumber: user.PendingStudentNumber,
                        RequestedAt: requestedAtDisplay)));
            }

            if (isAdmin && isApproved && !string.IsNullOrWhiteSpace(user.PendingPasswordHash))
            {
                var requestedAtDisplay = user.PendingPasswordRequestedAt is DateTimeOffset requestedUtc
                    ? KokuTime.ToManila(requestedUtc.UtcDateTime).ToString("MMM d, yyyy · h:mm tt")
                    : "Pending review";

                pendingPwChanges.Add((
                    user.PendingPasswordRequestedAt ?? DateTimeOffset.MinValue,
                    new PendingPasswordChangeRequest(
                        UserId: user.Id,
                        FullName: member.FullName,
                        Initials: member.Initials,
                        StudentNumber: user.StudentID,
                        RequestedAt: requestedAtDisplay)));
            }

            if (isAdmin && isApproved &&
                enrollmentTokenByUser.TryGetValue(user.Id, out var rawEnrollToken) &&
                EnrollmentChangeRequestStore.TryDeserialize(rawEnrollToken, out var enrollPayload) &&
                enrollPayload is not null)
            {
                var requestedAtDisplay = KokuTime.ToManila(enrollPayload.RequestedAt.UtcDateTime)
                    .ToString("MMM d, yyyy · h:mm tt");

                pendingEnrollmentChanges.Add((
                    enrollPayload.RequestedAt,
                    new PendingEnrollmentChangeRequest(
                        UserId: user.Id,
                        FullName: member.FullName,
                        Initials: member.Initials,
                        StudentNumber: user.StudentID,
                        CurrentStanding: member.EnrollmentStatus,
                        RequestedStanding: enrollPayload.Standing,
                        RequestedCourses: enrollPayload.Courses,
                        RequestedAt: requestedAtDisplay)));
            }
        }

        var enrolledCountsByCourse = subjectRows
            .Where(x => approvedUserIds.Contains(x.UserId))
            .GroupBy(x => x.CourseCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Select(x => x.UserId).Distinct(StringComparer.Ordinal).Count(), StringComparer.OrdinalIgnoreCase);

        var catalogSubjects = await dbContext.Subjects
            .AsNoTracking()
            .Where(s => !s.IsArchived && (s.CourseFolder == null || !s.CourseFolder.IsArchived))
            .OrderBy(s => s.CourseCode)
            .Select(s => new { s.CourseCode, s.CourseTitle })
            .ToListAsync();

        var subjectOptions = catalogSubjects
            .Select(s => new RosterSubjectOption(
                s.CourseCode,
                s.CourseTitle,
                enrolledCountsByCourse.GetValueOrDefault(s.CourseCode, 0)))
            .ToList();

        var orderedSnChanges = pendingSnChanges
            .OrderBy(x => x.RequestedOrder)
            .Select(x => x.Request)
            .ToList();

        var orderedPwChanges = pendingPwChanges
            .OrderBy(x => x.RequestedOrder)
            .Select(x => x.Request)
            .ToList();

        var orderedEnrollmentChanges = pendingEnrollmentChanges
            .OrderBy(x => x.RequestedOrder)
            .Select(x => x.Request)
            .ToList();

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
            SubjectOptions = subjectOptions,
            PendingStudentNumberChanges = orderedSnChanges,
            PendingPasswordChanges = orderedPwChanges,
            PendingEnrollmentChanges = orderedEnrollmentChanges,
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

        // StudentSubjects uses DeleteBehavior.NoAction; clear enrollments before removing or rejecting.
        var enrollments = await dbContext.StudentSubjects
            .Where(ss => ss.UserId == targetUserId)
            .ToListAsync();

        if (enrollments.Count > 0)
        {
            dbContext.StudentSubjects.RemoveRange(enrollments);
            await dbContext.SaveChangesAsync();
        }

        // Preserve referential integrity if a re-registered removed member has historical records.
        var hasHistoricalRecords =
            await dbContext.Announcements.AsNoTracking().AnyAsync(a => a.UserId == targetUserId) ||
            await dbContext.Calendars.AsNoTracking().AnyAsync(c => c.UserId == targetUserId) ||
            await dbContext.ToDos.AsNoTracking().AnyAsync(t => t.UserId == targetUserId);

        if (hasHistoricalRecords)
        {
            user.IsApproved = false;
            user.AccountStatus = "REJECTED";
            user.OfficerPosition = null;
            user.PendingStudentNumber = null;
            user.PendingStudentNumberRequestedAt = null;
            user.PendingPasswordHash = null;
            user.PendingPasswordRequestedAt = null;

            var softRejectResult = await userManager.UpdateAsync(user);
            if (!softRejectResult.Succeeded)
            {
                return new AdminActionResult(
                    false,
                    string.Join(" ", softRejectResult.Errors.Select(e => e.Description)));
            }

            await userManager.UpdateSecurityStampAsync(user);
            return new AdminActionResult(true);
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
        user.PendingPasswordHash = null;
        user.PendingPasswordRequestedAt = null;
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

    public async Task<AdminActionResult> RemoveMemberAsync(string targetUserId, string actingAdminId)
    {
        if (string.IsNullOrWhiteSpace(targetUserId))
        {
            return new AdminActionResult(false, "Invalid user identifier.");
        }

        if (string.Equals(targetUserId, actingAdminId, StringComparison.Ordinal))
        {
            return new AdminActionResult(false, "You cannot remove your own account.");
        }

        var user = await userManager.FindByIdAsync(targetUserId);
        if (user is null)
        {
            return new AdminActionResult(false, "User account was not found.");
        }

        if (await userManager.IsInRoleAsync(user, Roles.Admin))
        {
            return new AdminActionResult(false, "Administrator accounts cannot be removed.");
        }

        if (string.Equals(user.AccountStatus, "REMOVED", StringComparison.OrdinalIgnoreCase))
        {
            return new AdminActionResult(false, "This account has already been removed.");
        }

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

        // Soft-remove only: revoke section access immediately while preserving historical records.
        user.IsApproved = false;
        user.AccountStatus = "REMOVED";
        user.OfficerPosition = null;
        user.PendingStudentNumber = null;
        user.PendingStudentNumberRequestedAt = null;
        user.PendingPasswordHash = null;
        user.PendingPasswordRequestedAt = null;

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return new AdminActionResult(
                false,
                string.Join(" ", updateResult.Errors.Select(e => e.Description)));
        }

        await RemovePendingEnrollmentTokenAsync(targetUserId);
        await userManager.UpdateSecurityStampAsync(user);
        return new AdminActionResult(true);
    }

    public async Task<StudentNumberChangeActionResult> ApproveStudentNumberChangeAsync(
        string targetUserId,
        string actingAdminId)
    {
        if (string.IsNullOrWhiteSpace(targetUserId))
        {
            return new StudentNumberChangeActionResult(false, ErrorMessage: "Invalid user identifier.");
        }

        var user = await userManager.FindByIdAsync(targetUserId);
        if (user is null)
        {
            return new StudentNumberChangeActionResult(false, ErrorMessage: "User account was not found.");
        }

        if (!user.IsApproved ||
            !string.Equals(user.AccountStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase))
        {
            return new StudentNumberChangeActionResult(false, ErrorMessage: "Only active approved accounts can update their student number.");
        }

        var requested = user.PendingStudentNumber?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(requested))
        {
            return new StudentNumberChangeActionResult(false, ErrorMessage: "There is no pending student number change request for this member.");
        }

        var normalizedRequested = userManager.NormalizeName(requested);
        var inUse = await dbContext.Users
            .AsNoTracking()
            .AnyAsync(u =>
                u.Id != targetUserId &&
                (u.StudentID == requested ||
                 (normalizedRequested != null && u.NormalizedUserName == normalizedRequested) ||
                 u.PendingStudentNumber == requested));

        if (inUse)
        {
            return new StudentNumberChangeActionResult(
                false,
                ErrorMessage: $"Student Number {requested} is already assigned to another account or pending request.");
        }

        var setUserNameResult = await userManager.SetUserNameAsync(user, requested);
        if (!setUserNameResult.Succeeded)
        {
            return new StudentNumberChangeActionResult(
                false,
                ErrorMessage: string.Join(" ", setUserNameResult.Errors.Select(e => e.Description)));
        }

        user.StudentID = requested;
        user.PendingStudentNumber = null;
        user.PendingStudentNumberRequestedAt = null;

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return new StudentNumberChangeActionResult(
                false,
                ErrorMessage: string.Join(" ", updateResult.Errors.Select(e => e.Description)));
        }

        await userManager.UpdateSecurityStampAsync(user);
        return new StudentNumberChangeActionResult(true, UpdatedStudentNumber: requested);
    }

    public async Task<AdminActionResult> RejectStudentNumberChangeAsync(
        string targetUserId,
        string actingAdminId)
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

        if (string.IsNullOrWhiteSpace(user.PendingStudentNumber))
        {
            return new AdminActionResult(false, "There is no pending student number change request for this member.");
        }

        user.PendingStudentNumber = null;
        user.PendingStudentNumberRequestedAt = null;

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return new AdminActionResult(
                false,
                string.Join(" ", updateResult.Errors.Select(e => e.Description)));
        }

        return new AdminActionResult(true);
    }

    public async Task<AdminActionResult> ApprovePasswordChangeAsync(
        string targetUserId,
        string actingAdminId)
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

        if (string.Equals(user.AccountStatus, "REMOVED", StringComparison.OrdinalIgnoreCase) ||
            !user.IsApproved ||
            !string.Equals(user.AccountStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase))
        {
            return new AdminActionResult(false, "Only active approved accounts can apply a pending password change.");
        }

        if (string.IsNullOrWhiteSpace(user.PendingPasswordHash))
        {
            return new AdminActionResult(false, "There is no pending password change request for this member.");
        }

        // Apply the verified Identity password hash atomically and clear pending fields.
        user.PasswordHash = user.PendingPasswordHash;
        user.PendingPasswordHash = null;
        user.PendingPasswordRequestedAt = null;
        user.MustChangePassword = false;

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

    public async Task<AdminActionResult> RejectPasswordChangeAsync(
        string targetUserId,
        string actingAdminId)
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

        if (string.IsNullOrWhiteSpace(user.PendingPasswordHash) && !user.PendingPasswordRequestedAt.HasValue)
        {
            return new AdminActionResult(false, "There is no pending password change request for this member.");
        }

        user.PendingPasswordHash = null;
        user.PendingPasswordRequestedAt = null;

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return new AdminActionResult(
                false,
                string.Join(" ", updateResult.Errors.Select(e => e.Description)));
        }

        return new AdminActionResult(true);
    }

    public async Task<EnrollmentChangeActionResult> ApproveEnrollmentChangeAsync(
        string targetUserId,
        string actingAdminId)
    {
        if (string.IsNullOrWhiteSpace(targetUserId))
        {
            return new EnrollmentChangeActionResult(false, ErrorMessage: "Invalid user identifier.");
        }

        var user = await userManager.FindByIdAsync(targetUserId);
        if (user is null)
        {
            return new EnrollmentChangeActionResult(false, ErrorMessage: "User account was not found.");
        }

        if (string.Equals(user.AccountStatus, "REMOVED", StringComparison.OrdinalIgnoreCase) ||
            !user.IsApproved ||
            !string.Equals(user.AccountStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase))
        {
            return new EnrollmentChangeActionResult(false, ErrorMessage: "Only active approved accounts can apply an enrollment change.");
        }

        var tokenRow = await dbContext.UserTokens.FirstOrDefaultAsync(t =>
            t.UserId == targetUserId &&
            t.LoginProvider == EnrollmentChangeRequestStore.LoginProvider &&
            t.Name == EnrollmentChangeRequestStore.TokenName);

        if (tokenRow is null ||
            !EnrollmentChangeRequestStore.TryDeserialize(tokenRow.Value, out var payload) ||
            payload is null)
        {
            return new EnrollmentChangeActionResult(false, ErrorMessage: "There is no pending course or standing change request for this member.");
        }

        var availableCodes = await dbContext.Subjects
            .AsNoTracking()
            .Where(s => !s.IsArchived && (s.CourseFolder == null || !s.CourseFolder.IsArchived))
            .OrderBy(s => s.CourseCode)
            .Select(s => s.CourseCode)
            .ToListAsync();

        var isIrregular = string.Equals(
            payload.Standing,
            RegisterViewModel.Irregular,
            StringComparison.OrdinalIgnoreCase);

        var targetCodes = isIrregular
            ? availableCodes
                .Where(c => payload.Courses.Contains(c, StringComparer.OrdinalIgnoreCase))
                .ToHashSet(StringComparer.OrdinalIgnoreCase)
            : availableCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (isIrregular && availableCodes.Count > 0 && targetCodes.Count == 0)
        {
            return new EnrollmentChangeActionResult(false, ErrorMessage: "None of the requested courses are active anymore.");
        }

        var currentRows = await dbContext.StudentSubjects
            .Where(ss => ss.UserId == targetUserId)
            .ToListAsync();

        var currentSet = currentRows
            .Select(r => r.CourseCode)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var availableSet = new HashSet<string>(availableCodes, StringComparer.OrdinalIgnoreCase);

        // Preserve archived course enrollments; update only active catalog courses.
        var toRemove = currentRows
            .Where(r => availableSet.Contains(r.CourseCode) && !targetCodes.Contains(r.CourseCode))
            .ToList();

        var toAdd = targetCodes
            .Where(code => !currentSet.Contains(code))
            .Select(code => new StudentSubject
            {
                UserId = targetUserId,
                CourseCode = code
            })
            .ToList();

        if (toRemove.Count > 0)
        {
            dbContext.StudentSubjects.RemoveRange(toRemove);
        }

        if (toAdd.Count > 0)
        {
            dbContext.StudentSubjects.AddRange(toAdd);
        }

        var effectiveIrregular = isIrregular &&
            !(availableCodes.Count > 0 && targetCodes.Count == availableCodes.Count);

        user.EnrollmentStatus = effectiveIrregular
            ? RegisterViewModel.Irregular
            : RegisterViewModel.Regular;

        dbContext.UserTokens.Remove(tokenRow);
        await dbContext.SaveChangesAsync();

        var updatedCourses = targetCodes
            .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new EnrollmentChangeActionResult(
            Succeeded: true,
            UpdatedStanding: user.EnrollmentStatus,
            UpdatedCourses: updatedCourses);
    }

    public async Task<AdminActionResult> RejectEnrollmentChangeAsync(
        string targetUserId,
        string actingAdminId)
    {
        if (string.IsNullOrWhiteSpace(targetUserId))
        {
            return new AdminActionResult(false, "Invalid user identifier.");
        }

        var tokenRow = await dbContext.UserTokens.FirstOrDefaultAsync(t =>
            t.UserId == targetUserId &&
            t.LoginProvider == EnrollmentChangeRequestStore.LoginProvider &&
            t.Name == EnrollmentChangeRequestStore.TokenName);

        if (tokenRow is null)
        {
            return new AdminActionResult(false, "There is no pending course or standing change request for this member.");
        }

        dbContext.UserTokens.Remove(tokenRow);
        await dbContext.SaveChangesAsync();
        return new AdminActionResult(true);
    }

    private async Task RemovePendingEnrollmentTokenAsync(string userId)
    {
        var tokenRow = await dbContext.UserTokens.FirstOrDefaultAsync(t =>
            t.UserId == userId &&
            t.LoginProvider == EnrollmentChangeRequestStore.LoginProvider &&
            t.Name == EnrollmentChangeRequestStore.TokenName);

        if (tokenRow is not null)
        {
            dbContext.UserTokens.Remove(tokenRow);
            await dbContext.SaveChangesAsync();
        }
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
