using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ANQS.COMP019.Web.Services;

/// <summary>
/// Implements asynchronous user settings workflows for username updates and enrolled courses.
/// </summary>
public sealed class SettingsService(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : ISettingsService
{
    public async Task<SettingsPageViewModel?> GetSettingsAsync(string userId, bool isAdmin)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return null;
        }

        var roles = await userManager.GetRolesAsync(user);
        var roleLabel = ResolveRoleLabel(roles);

        var subjects = await dbContext.Subjects
            .OrderBy(s => s.CourseCode)
            .ToListAsync();

        var enrolledCodes = await dbContext.StudentSubjects
            .Where(ss => ss.UserId == userId)
            .Select(ss => ss.CourseCode)
            .ToListAsync();

        var enrolledSet = new HashSet<string>(enrolledCodes, StringComparer.OrdinalIgnoreCase);

        var options = subjects
            .Select(s => new SubjectOptionItem
            {
                CourseCode = s.CourseCode,
                CourseTitle = s.CourseTitle,
                IsEnrolled = enrolledSet.Contains(s.CourseCode)
            })
            .ToList();

        return new SettingsPageViewModel
        {
            FullName = $"{user.FirstName} {user.LastName}".Trim(),
            StudentID = user.StudentID,
            RoleLabel = roleLabel,
            AccountStatus = user.AccountStatus,
            IsAdmin = isAdmin,
            TotalCoursesCount = subjects.Count,
            EnrolledCount = options.Count(o => o.IsEnrolled),
            UsernameForm = new UpdateUsernameViewModel
            {
                UserName = user.UserName ?? user.StudentID
            },
            EnrollmentForm = new UpdateEnrollmentsViewModel
            {
                EnrollmentStatus = user.EnrollmentStatus,
                SelectedSubjects = options
                    .Where(o => o.IsEnrolled)
                    .Select(o => o.CourseCode)
                    .ToList()
            },
            AvailableSubjects = options
        };
    }

    public async Task<SettingsOperationResult> UpdateUsernameAsync(
        string userId,
        UpdateUsernameViewModel model)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return new SettingsOperationResult(
                Succeeded: false,
                ErrorMessage: "User account could not be found.");
        }

        var cleanUserName = model.UserName;
        var normalized = userManager.NormalizeName(cleanUserName);

        var taken = await userManager.Users.AnyAsync(
            u => u.Id != userId && u.NormalizedUserName == normalized);

        if (taken)
        {
            return new SettingsOperationResult(
                Succeeded: false,
                ErrorField: nameof(UpdateUsernameViewModel.UserName),
                ErrorMessage: $"Username '{cleanUserName}' is already taken.");
        }

        var setResult = await userManager.SetUserNameAsync(user, cleanUserName);
        if (!setResult.Succeeded)
        {
            return new SettingsOperationResult(
                Succeeded: false,
                ErrorField: nameof(UpdateUsernameViewModel.UserName),
                ErrorMessage: string.Join(" ", setResult.Errors.Select(e => e.Description)));
        }

        await signInManager.RefreshSignInAsync(user);

        return new SettingsOperationResult(Succeeded: true);
    }

    public async Task<SettingsOperationResult> UpdateEnrollmentsAsync(
        string userId,
        UpdateEnrollmentsViewModel model)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return new SettingsOperationResult(
                Succeeded: false,
                ErrorMessage: "User account could not be found.");
        }

        var availableCodes = await dbContext.Subjects
            .Select(s => s.CourseCode)
            .ToListAsync();

        var isIrregular = string.Equals(
            model.EnrollmentStatus,
            RegisterViewModel.Irregular,
            StringComparison.OrdinalIgnoreCase);

        HashSet<string> targetCodes;
        if (isIrregular)
        {
            var pickedSet = new HashSet<string>(
                (model.SelectedSubjects ?? []).Where(s => !string.IsNullOrWhiteSpace(s)),
                StringComparer.OrdinalIgnoreCase);

            targetCodes = availableCodes
                .Where(pickedSet.Contains)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (availableCodes.Count > 0 && targetCodes.Count == 0)
            {
                return new SettingsOperationResult(
                    Succeeded: false,
                    ErrorField: nameof(UpdateEnrollmentsViewModel.SelectedSubjects),
                    ErrorMessage: "Select at least one enrolled course.");
            }
        }
        else
        {
            targetCodes = availableCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        var currentRows = await dbContext.StudentSubjects
            .Where(ss => ss.UserId == userId)
            .ToListAsync();

        var currentSet = currentRows
            .Select(r => r.CourseCode)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var toRemove = currentRows
            .Where(r => !targetCodes.Contains(r.CourseCode))
            .ToList();

        var toAdd = targetCodes
            .Where(code => !currentSet.Contains(code))
            .Select(code => new StudentSubject
            {
                UserId = userId,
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

        user.EnrollmentStatus = isIrregular
            ? RegisterViewModel.Irregular
            : RegisterViewModel.Regular;

        await dbContext.SaveChangesAsync();

        return new SettingsOperationResult(Succeeded: true);
    }

    private static string ResolveRoleLabel(IList<string> roles)
    {
        if (roles.Contains(Roles.Admin, StringComparer.OrdinalIgnoreCase))
        {
            return "Admin";
        }

        if (roles.Contains(Roles.Officer, StringComparer.OrdinalIgnoreCase))
        {
            return "Class Officer";
        }

        return "Student";
    }
}
