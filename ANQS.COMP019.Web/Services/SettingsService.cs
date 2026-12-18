using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ANQS.COMP019.Web.Services;

/// <summary>
/// Implements asynchronous user settings workflows for Student Number change requests and enrolled courses.
/// </summary>
public sealed class SettingsService(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    TimeProvider timeProvider) : ISettingsService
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
            .AsNoTracking()
            .Where(s => !s.IsArchived && (s.CourseFolder == null || !s.CourseFolder.IsArchived))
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
            PendingStudentNumber = user.PendingStudentNumber,
            PendingStudentNumberRequestedAt = user.PendingStudentNumberRequestedAt,
            HasPendingPasswordChange = !string.IsNullOrWhiteSpace(user.PendingPasswordHash) && user.PendingPasswordRequestedAt.HasValue,
            PendingPasswordRequestedAtDisplay = user.PendingPasswordRequestedAt is DateTimeOffset pwReqUtc
                ? KokuTime.ToManila(pwReqUtc.UtcDateTime).ToString("MMM d, yyyy · h:mm tt")
                : null,
            RoleLabel = roleLabel,
            AccountStatus = user.AccountStatus,
            IsAdmin = isAdmin,
            TotalCoursesCount = subjects.Count,
            EnrolledCount = options.Count(o => o.IsEnrolled),
            StudentNumberForm = new RequestStudentNumberChangeViewModel
            {
                RequestedStudentNumber = user.PendingStudentNumber ?? string.Empty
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

    public async Task<SettingsOperationResult> RequestStudentNumberChangeAsync(
        string userId,
        RequestStudentNumberChangeViewModel model)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return new SettingsOperationResult(
                Succeeded: false,
                ErrorMessage: "User account could not be found.");
        }

        var requested = model.RequestedStudentNumber.Trim().ToUpperInvariant();
        if (string.Equals(requested, user.StudentID, StringComparison.OrdinalIgnoreCase))
        {
            return new SettingsOperationResult(
                Succeeded: false,
                ErrorField: nameof(RequestStudentNumberChangeViewModel.RequestedStudentNumber),
                ErrorMessage: "Enter a Student Number different from your current one.");
        }

        var normalized = userManager.NormalizeName(requested);
        var inUse = await userManager.Users.AnyAsync(
            u => u.Id != userId &&
                 (u.StudentID == requested ||
                  u.NormalizedUserName == normalized ||
                  u.PendingStudentNumber == requested));

        if (inUse)
        {
            return new SettingsOperationResult(
                Succeeded: false,
                ErrorField: nameof(RequestStudentNumberChangeViewModel.RequestedStudentNumber),
                ErrorMessage: $"Student Number '{requested}' is already registered or has a pending request.");
        }

        user.PendingStudentNumber = requested;
        user.PendingStudentNumberRequestedAt = timeProvider.GetUtcNow();

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return new SettingsOperationResult(
                Succeeded: false,
                ErrorField: nameof(RequestStudentNumberChangeViewModel.RequestedStudentNumber),
                ErrorMessage: string.Join(" ", updateResult.Errors.Select(e => e.Description)));
        }

        return new SettingsOperationResult(Succeeded: true);
    }

    public async Task<SettingsOperationResult> CancelStudentNumberChangeAsync(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return new SettingsOperationResult(
                Succeeded: false,
                ErrorMessage: "User account could not be found.");
        }

        if (string.IsNullOrWhiteSpace(user.PendingStudentNumber))
        {
            return new SettingsOperationResult(Succeeded: true);
        }

        user.PendingStudentNumber = null;
        user.PendingStudentNumberRequestedAt = null;

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return new SettingsOperationResult(
                Succeeded: false,
                ErrorMessage: string.Join(" ", updateResult.Errors.Select(e => e.Description)));
        }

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
            .AsNoTracking()
            .Where(s => !s.IsArchived && (s.CourseFolder == null || !s.CourseFolder.IsArchived))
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

        var availableSet = new HashSet<string>(availableCodes, StringComparer.OrdinalIgnoreCase);

        // Preserve historical enrollments for archived courses; only modify active course enrollments.
        var toRemove = currentRows
            .Where(r => availableSet.Contains(r.CourseCode) && !targetCodes.Contains(r.CourseCode))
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
