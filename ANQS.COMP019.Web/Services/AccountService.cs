using System.Security.Claims;
using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ANQS.COMP019.Web.Services;

/// <summary>
/// Implements authentication, student registration with subject enrollments, and password updates.
/// </summary>
public class AccountService(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    RoleManager<IdentityRole> roleManager,
    TimeProvider timeProvider) : IAccountService
{
    public async Task<LoginResult> LoginAsync(LoginViewModel model)
    {
        var studentId = model.StudentNumber.Trim().ToUpperInvariant();
        var user = await userManager.Users
            .FirstOrDefaultAsync(u => u.StudentID == studentId);

        if (user is null)
        {
            return new LoginResult(LoginOutcome.InvalidCredentials);
        }

        var checkResult = await signInManager.CheckPasswordSignInAsync(
            user,
            model.Password,
            lockoutOnFailure: true);

        if (checkResult.IsLockedOut)
        {
            return new LoginResult(LoginOutcome.LockedOut);
        }

        if (!checkResult.Succeeded)
        {
            return new LoginResult(LoginOutcome.InvalidCredentials);
        }

        if (string.Equals(
                user.AccountStatus,
                "REMOVED",
                StringComparison.OrdinalIgnoreCase))
        {
            return new LoginResult(LoginOutcome.Removed);
        }

        if (!user.IsApproved ||
            !string.Equals(
                user.AccountStatus,
                "ACTIVE",
                StringComparison.OrdinalIgnoreCase))
        {
            return new LoginResult(LoginOutcome.Unapproved);
        }

        RecordSuccessfulLogin(user, timeProvider.GetUtcNow());
        await userManager.UpdateAsync(user);

        await signInManager.SignInAsync(user, isPersistent: false);

        return new LoginResult(
            user.MustChangePassword
                ? LoginOutcome.MustChangePassword
                : LoginOutcome.Success);
    }

    public async Task<IReadOnlyList<SubjectOptionItem>> GetAvailableSubjectsAsync() =>
        await dbContext.Subjects
            .AsNoTracking()
            .Where(s => !s.IsArchived && (s.CourseFolder == null || !s.CourseFolder.IsArchived))
            .OrderBy(s => s.CourseCode)
            .Select(s => new SubjectOptionItem
            {
                CourseCode = s.CourseCode,
                CourseTitle = s.CourseTitle
            })
            .ToListAsync();

    public static bool IsFirstLoginSession(ApplicationUser? user) =>
        user is not null &&
        user.LoginCount == 1 &&
        user.LastLoginAt.HasValue;

    public static void RecordSuccessfulLogin(ApplicationUser user, DateTimeOffset utcNow)
    {
        user.LoginCount = user.LoginCount < int.MaxValue ? user.LoginCount + 1 : int.MaxValue;
        user.LastLoginAt = utcNow;
    }

    public static bool CanReRegisterAccount(ApplicationUser? user) =>
        user is not null &&
        !user.IsApproved &&
        (string.Equals(user.AccountStatus, "REMOVED", StringComparison.OrdinalIgnoreCase) ||
         string.Equals(user.AccountStatus, "REJECTED", StringComparison.OrdinalIgnoreCase));

    public static void ResetUserForReRegistration(
        ApplicationUser user,
        RegisterViewModel model,
        string studentId,
        string newPasswordHash)
    {
        user.StudentID = studentId;
        user.FirstName = model.FirstName;
        user.LastName = model.LastName;
        user.EnrollmentStatus = model.EnrollmentStatus;
        user.IsApproved = false;
        user.AccountStatus = "PENDING";
        user.MustChangePassword = false;
        user.OfficerPosition = null;
        user.PendingStudentNumber = null;
        user.PendingStudentNumberRequestedAt = null;
        user.PendingPasswordHash = null;
        user.PendingPasswordRequestedAt = null;
        user.LastLoginAt = null;
        user.LoginCount = 0;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        user.PasswordHash = newPasswordHash;
    }

    public async Task<RegisterResult> RegisterAsync(RegisterViewModel model)
    {
        var studentId = model.StudentNumber;
        var normalizedStudentId = userManager.NormalizeName(studentId);
        var existingUser = await userManager.Users
            .FirstOrDefaultAsync(u =>
                u.StudentID == studentId ||
                (normalizedStudentId != null && u.NormalizedUserName == normalizedStudentId));

        var pendingSnClaim = await userManager.Users
            .AsNoTracking()
            .AnyAsync(u =>
                (existingUser == null || u.Id != existingUser.Id) &&
                u.PendingStudentNumber == studentId &&
                u.AccountStatus != "REMOVED" &&
                u.AccountStatus != "REJECTED");

        if (pendingSnClaim)
        {
            return new RegisterResult(
                Succeeded: false,
                DuplicateField: nameof(RegisterViewModel.StudentNumber),
                Errors: ["This Student Number is already registered."]);
        }

        if (existingUser is not null)
        {
            var canRecycle = CanReRegisterAccount(existingUser) &&
                             !await userManager.IsInRoleAsync(existingUser, Roles.Admin);
            if (!canRecycle)
            {
                return new RegisterResult(
                    Succeeded: false,
                    DuplicateField: nameof(RegisterViewModel.StudentNumber),
                    Errors: ["This Student Number is already registered."]);
            }
        }

        var availableSubjects = await dbContext.Subjects
            .AsNoTracking()
            .Where(s => !s.IsArchived && (s.CourseFolder == null || !s.CourseFolder.IsArchived))
            .Select(s => s.CourseCode)
            .ToListAsync();

        var isIrregular = string.Equals(
            model.EnrollmentStatus,
            RegisterViewModel.Irregular,
            StringComparison.OrdinalIgnoreCase);

        if (isIrregular && availableSubjects.Count > 0)
        {
            var picked = (model.SelectedSubjects ?? [])
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList();

            if (picked.Count == 0)
            {
                return new RegisterResult(
                    Succeeded: false,
                    DuplicateField: nameof(RegisterViewModel.SelectedSubjects),
                    Errors: ["Select at least one enrolled subject."]);
            }

            var availableSet = new HashSet<string>(availableSubjects, StringComparer.OrdinalIgnoreCase);
            if (picked.Any(code => !availableSet.Contains(code)))
            {
                return new RegisterResult(
                    Succeeded: false,
                    DuplicateField: nameof(RegisterViewModel.SelectedSubjects),
                    Errors: ["One or more selected subjects are not valid."]);
            }
        }

        if (existingUser is not null)
        {
            return await ReRegisterRemovedUserAsync(existingUser, model, studentId, availableSubjects);
        }

        // ASP.NET Identity requires a unique non-empty UserName; default to StudentID until customized later.
        var initialUserName = await userManager.Users.AnyAsync(u => u.UserName == studentId)
            ? $"{studentId}-{Guid.NewGuid():N}"
            : studentId;

        var user = new ApplicationUser
        {
            UserName = initialUserName,
            StudentID = studentId,
            FirstName = model.FirstName,
            LastName = model.LastName,
            EnrollmentStatus = model.EnrollmentStatus,
            IsApproved = false,
            AccountStatus = "PENDING",
            MustChangePassword = false
        };

        var createResult = await userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            return new RegisterResult(
                Succeeded: false,
                Errors: createResult.Errors.Select(e => e.Description).ToList());
        }

        try
        {
            if (!await roleManager.RoleExistsAsync(Roles.Student))
            {
                var createRoleResult = await roleManager.CreateAsync(new IdentityRole(Roles.Student));
                if (!createRoleResult.Succeeded)
                {
                    await userManager.DeleteAsync(user);
                    return new RegisterResult(
                        Succeeded: false,
                        Errors: createRoleResult.Errors.Select(e => e.Description).ToList());
                }
            }

            var roleResult = await userManager.AddToRoleAsync(user, Roles.Student);
            if (!roleResult.Succeeded)
            {
                await userManager.DeleteAsync(user);
                return new RegisterResult(
                    Succeeded: false,
                    Errors: roleResult.Errors.Select(e => e.Description).ToList());
            }

            var enrolledCodes = ResolveEnrolledSubjects(model, availableSubjects);

            if (enrolledCodes.Count > 0)
            {
                foreach (var code in enrolledCodes)
                {
                    dbContext.StudentSubjects.Add(new StudentSubject
                    {
                        UserId = user.Id,
                        CourseCode = code
                    });
                }

                await dbContext.SaveChangesAsync();
            }

            return new RegisterResult(Succeeded: true);
        }
        catch
        {
            // Avoid leaving a user without their role or subject enrollments if saving fails.
            await userManager.DeleteAsync(user);
            throw;
        }
    }

    private async Task<RegisterResult> ReRegisterRemovedUserAsync(
        ApplicationUser existingUser,
        RegisterViewModel model,
        string studentId,
        IReadOnlyList<string> availableSubjects)
    {
        foreach (var validator in userManager.PasswordValidators)
        {
            var validation = await validator.ValidateAsync(userManager, existingUser, model.Password);
            if (!validation.Succeeded)
            {
                return new RegisterResult(
                    Succeeded: false,
                    DuplicateField: nameof(RegisterViewModel.Password),
                    Errors: validation.Errors.Select(e => e.Description).ToList());
            }
        }

        if (!await roleManager.RoleExistsAsync(Roles.Student))
        {
            var createRoleResult = await roleManager.CreateAsync(new IdentityRole(Roles.Student));
            if (!createRoleResult.Succeeded)
            {
                return new RegisterResult(
                    Succeeded: false,
                    Errors: createRoleResult.Errors.Select(e => e.Description).ToList());
            }
        }

        // Clear any stale non-Student roles (e.g., former Officer role) and custom claims.
        var existingRoles = await userManager.GetRolesAsync(existingUser);
        var rolesToRemove = existingRoles
            .Where(r => !string.Equals(r, Roles.Student, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (rolesToRemove.Count > 0)
        {
            var removeRolesResult = await userManager.RemoveFromRolesAsync(existingUser, rolesToRemove);
            if (!removeRolesResult.Succeeded)
            {
                return new RegisterResult(
                    Succeeded: false,
                    Errors: removeRolesResult.Errors.Select(e => e.Description).ToList());
            }
        }

        if (!existingRoles.Contains(Roles.Student, StringComparer.OrdinalIgnoreCase))
        {
            var addStudentResult = await userManager.AddToRoleAsync(existingUser, Roles.Student);
            if (!addStudentResult.Succeeded)
            {
                return new RegisterResult(
                    Succeeded: false,
                    Errors: addStudentResult.Errors.Select(e => e.Description).ToList());
            }
        }

        var existingClaims = await userManager.GetClaimsAsync(existingUser);
        if (existingClaims.Count > 0)
        {
            var removeClaimsResult = await userManager.RemoveClaimsAsync(existingUser, existingClaims);
            if (!removeClaimsResult.Succeeded)
            {
                return new RegisterResult(
                    Succeeded: false,
                    Errors: removeClaimsResult.Errors.Select(e => e.Description).ToList());
            }
        }

        if (!string.Equals(existingUser.UserName, studentId, StringComparison.Ordinal))
        {
            var setNameResult = await userManager.SetUserNameAsync(existingUser, studentId);
            if (!setNameResult.Succeeded)
            {
                return new RegisterResult(
                    Succeeded: false,
                    Errors: setNameResult.Errors.Select(e => e.Description).ToList());
            }
        }

        // Reset into a fresh PENDING registration requiring Class President approval.
        var newPasswordHash = userManager.PasswordHasher.HashPassword(existingUser, model.Password);
        ResetUserForReRegistration(existingUser, model, studentId, newPasswordHash);

        var updateResult = await userManager.UpdateAsync(existingUser);
        if (!updateResult.Succeeded)
        {
            return new RegisterResult(
                Succeeded: false,
                Errors: updateResult.Errors.Select(e => e.Description).ToList());
        }

        await userManager.UpdateSecurityStampAsync(existingUser);

        // Replace old enrollments cleanly (save removals first so unique (UserId, CourseCode) never collides).
        var oldEnrollments = await dbContext.StudentSubjects
            .Where(ss => ss.UserId == existingUser.Id)
            .ToListAsync();
        if (oldEnrollments.Count > 0)
        {
            dbContext.StudentSubjects.RemoveRange(oldEnrollments);
            await dbContext.SaveChangesAsync();
        }

        var staleEnrollToken = await dbContext.UserTokens.FirstOrDefaultAsync(t =>
            t.UserId == existingUser.Id &&
            t.LoginProvider == EnrollmentChangeRequestStore.LoginProvider &&
            t.Name == EnrollmentChangeRequestStore.TokenName);
        if (staleEnrollToken is not null)
        {
            dbContext.UserTokens.Remove(staleEnrollToken);
            await dbContext.SaveChangesAsync();
        }

        var enrolledCodes = ResolveEnrolledSubjects(model, availableSubjects);
        if (enrolledCodes.Count > 0)
        {
            foreach (var code in enrolledCodes)
            {
                dbContext.StudentSubjects.Add(new StudentSubject
                {
                    UserId = existingUser.Id,
                    CourseCode = code
                });
            }

            await dbContext.SaveChangesAsync();
        }

        return new RegisterResult(Succeeded: true);
    }

    public async Task<ChangePasswordResult> ChangePasswordAsync(
        string userId,
        ChangePasswordViewModel model)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return new ChangePasswordResult(
                Succeeded: false,
                Errors: ["User account could not be found."]);
        }

        if (!HasRequiredComplexity(model.NewPassword))
        {
            return new ChangePasswordResult(
                Succeeded: false,
                ErrorField: nameof(model.NewPassword),
                Errors: ["Password must include an uppercase letter, a lowercase letter, a number, and a special character."]);
        }

        if (string.Equals(model.CurrentPassword, model.NewPassword, StringComparison.Ordinal))
        {
            var message = user.MustChangePassword
                ? "New password must be different from your temporary password."
                : "New password must be different from your current one.";

            return new ChangePasswordResult(
                Succeeded: false,
                ErrorField: nameof(model.NewPassword),
                Errors: [message]);
        }

        var isAdmin = await userManager.IsInRoleAsync(user, Roles.Admin);
        var applyImmediately = user.MustChangePassword || isAdmin;

        if (applyImmediately)
        {
            var changeResult = await userManager.ChangePasswordAsync(
                user,
                model.CurrentPassword,
                model.NewPassword);

            if (!changeResult.Succeeded)
            {
                return new ChangePasswordResult(
                    Succeeded: false,
                    Errors: changeResult.Errors.Select(e => e.Description).ToList());
            }

            var needsFlagClear = user.MustChangePassword ||
                                 !string.IsNullOrWhiteSpace(user.PendingPasswordHash) ||
                                 user.PendingPasswordRequestedAt.HasValue;

            if (needsFlagClear)
            {
                user.MustChangePassword = false;
                user.PendingPasswordHash = null;
                user.PendingPasswordRequestedAt = null;
                var updateResult = await userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    return new ChangePasswordResult(
                        Succeeded: false,
                        Errors: updateResult.Errors.Select(e => e.Description).ToList());
                }
            }

            await signInManager.RefreshSignInAsync(user);

            return new ChangePasswordResult(Succeeded: true, QueuedForApproval: false);
        }

        // Non-Admin voluntary password change: verify current password and policy, then queue Identity hash for Admin approval.
        var currentValid = await userManager.CheckPasswordAsync(user, model.CurrentPassword);
        if (!currentValid)
        {
            return new ChangePasswordResult(
                Succeeded: false,
                ErrorField: nameof(model.CurrentPassword),
                Errors: ["Incorrect current password."]);
        }

        foreach (var validator in userManager.PasswordValidators)
        {
            var validation = await validator.ValidateAsync(userManager, user, model.NewPassword);
            if (!validation.Succeeded)
            {
                return new ChangePasswordResult(
                    Succeeded: false,
                    ErrorField: nameof(model.NewPassword),
                    Errors: validation.Errors.Select(e => e.Description).ToList());
            }
        }

        // Store ONLY the ASP.NET Core Identity password hash — never plaintext.
        user.PendingPasswordHash = userManager.PasswordHasher.HashPassword(user, model.NewPassword);
        user.PendingPasswordRequestedAt = timeProvider.GetUtcNow();

        var queueResult = await userManager.UpdateAsync(user);
        if (!queueResult.Succeeded)
        {
            return new ChangePasswordResult(
                Succeeded: false,
                Errors: queueResult.Errors.Select(e => e.Description).ToList());
        }

        return new ChangePasswordResult(Succeeded: true, QueuedForApproval: true);
    }

    public async Task<ChangePasswordResult> CancelPasswordChangeRequestAsync(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return new ChangePasswordResult(
                Succeeded: false,
                Errors: ["User account could not be found."]);
        }

        if (string.IsNullOrWhiteSpace(user.PendingPasswordHash) && !user.PendingPasswordRequestedAt.HasValue)
        {
            return new ChangePasswordResult(Succeeded: true);
        }

        user.PendingPasswordHash = null;
        user.PendingPasswordRequestedAt = null;

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return new ChangePasswordResult(
                Succeeded: false,
                Errors: updateResult.Errors.Select(e => e.Description).ToList());
        }

        return new ChangePasswordResult(Succeeded: true);
    }

    public Task LogoutAsync() => signInManager.SignOutAsync();

    public Task<ApplicationUser?> GetUserByPrincipalAsync(ClaimsPrincipal principal) =>
        userManager.GetUserAsync(principal);

    private static List<string> ResolveEnrolledSubjects(
        RegisterViewModel model,
        IReadOnlyList<string> availableSubjects)
    {
        if (!string.Equals(model.EnrollmentStatus, RegisterViewModel.Irregular, StringComparison.OrdinalIgnoreCase))
        {
            return availableSubjects
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        var selectedSet = new HashSet<string>(
            (model.SelectedSubjects ?? []).Where(s => !string.IsNullOrWhiteSpace(s)),
            StringComparer.OrdinalIgnoreCase);

        return availableSubjects
            .Where(selectedSet.Contains)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static bool HasRequiredComplexity(string password) =>
        !string.IsNullOrEmpty(password) &&
        password.Length >= 8 &&
        password.Any(char.IsAsciiLetterUpper) &&
        password.Any(char.IsAsciiLetterLower) &&
        password.Any(char.IsAsciiDigit) &&
        password.Any(c => !char.IsAsciiLetterOrDigit(c) && !char.IsWhiteSpace(c));
}
