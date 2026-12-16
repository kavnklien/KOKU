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
    RoleManager<IdentityRole> roleManager) : IAccountService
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

        if (!user.IsApproved ||
            !string.Equals(
                user.AccountStatus,
                "ACTIVE",
                StringComparison.OrdinalIgnoreCase))
        {
            return new LoginResult(LoginOutcome.Unapproved);
        }

        await signInManager.SignInAsync(user, isPersistent: false);

        return new LoginResult(
            user.MustChangePassword
                ? LoginOutcome.MustChangePassword
                : LoginOutcome.Success);
    }

    public async Task<RegisterResult> RegisterAsync(RegisterViewModel model)
    {
        var studentId = model.StudentNumber;
        var exists = await userManager.Users.AnyAsync(u => u.StudentID == studentId);

        if (exists)
        {
            return new RegisterResult(
                Succeeded: false,
                DuplicateField: nameof(RegisterViewModel.StudentNumber),
                Errors: ["This Student Number is already registered."]);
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

            var enrolledCodes = model.GetEnrolledSubjects()
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (enrolledCodes.Count > 0)
            {
                var existingCodes = await dbContext.Subjects
                    .Select(s => s.CourseCode)
                    .ToListAsync();

                var existingSet = new HashSet<string>(
                    existingCodes,
                    StringComparer.OrdinalIgnoreCase);

                var missingSubjects = enrolledCodes
                    .Where(code => !existingSet.Contains(code))
                    .Select(code => new Subject
                    {
                        CourseCode = code,
                        CourseTitle = code
                    })
                    .ToList();

                if (missingSubjects.Count > 0)
                {
                    dbContext.Subjects.AddRange(missingSubjects);
                }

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

        if (user.MustChangePassword &&
            string.Equals(model.CurrentPassword, model.NewPassword, StringComparison.Ordinal))
        {
            return new ChangePasswordResult(
                Succeeded: false,
                SameAsCurrentPassword: true,
                Errors: ["Your new password must be different from your temporary password."]);
        }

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

        if (user.MustChangePassword)
        {
            user.MustChangePassword = false;
            var updateResult = await userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                return new ChangePasswordResult(
                    Succeeded: false,
                    Errors: updateResult.Errors.Select(e => e.Description).ToList());
            }
        }

        await signInManager.RefreshSignInAsync(user);

        return new ChangePasswordResult(Succeeded: true);
    }

    public Task LogoutAsync() => signInManager.SignOutAsync();

    public Task<ApplicationUser?> GetUserByPrincipalAsync(ClaimsPrincipal principal) =>
        userManager.GetUserAsync(principal);
}
