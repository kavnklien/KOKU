using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ANQS.COMP019.Web.Services;

/// <summary>
/// Implements asynchronous user settings workflows:
/// Admins apply Student Number and enrollment updates directly; Students/Officers submit changes for Admin approval.
/// </summary>
public sealed class SettingsService(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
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
        var effectiveIsAdmin = isAdmin || roles.Contains(Roles.Admin, StringComparer.OrdinalIgnoreCase);

        var subjects = await dbContext.Subjects
            .AsNoTracking()
            .Where(s => !s.IsArchived && (s.CourseFolder == null || !s.CourseFolder.IsArchived))
            .OrderBy(s => s.CourseCode)
            .ToListAsync();

        var enrolledCodes = await dbContext.StudentSubjects
            .AsNoTracking()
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

        PendingEnrollmentChangeViewModel? pendingEnrollment = null;
        if (!effectiveIsAdmin)
        {
            var tokenRow = await dbContext.UserTokens
                .AsNoTracking()
                .FirstOrDefaultAsync(t =>
                    t.UserId == userId &&
                    t.LoginProvider == EnrollmentChangeRequestStore.LoginProvider &&
                    t.Name == EnrollmentChangeRequestStore.TokenName);

            if (tokenRow is not null &&
                EnrollmentChangeRequestStore.TryDeserialize(tokenRow.Value, out var payload) &&
                payload is not null)
            {
                var requestedAtDisplay = KokuTime.ToManila(payload.RequestedAt.UtcDateTime)
                    .ToString("MMM d, yyyy · h:mm tt");

                pendingEnrollment = new PendingEnrollmentChangeViewModel(
                    RequestedStanding: payload.Standing,
                    RequestedCourses: payload.Courses,
                    RequestedAtDisplay: requestedAtDisplay);
            }
        }

        return new SettingsPageViewModel
        {
            FullName = $"{user.FirstName} {user.LastName}".Trim(),
            StudentID = user.StudentID,
            PendingStudentNumber = effectiveIsAdmin ? null : user.PendingStudentNumber,
            PendingStudentNumberRequestedAt = effectiveIsAdmin ? null : user.PendingStudentNumberRequestedAt,
            HasPendingPasswordChange = !effectiveIsAdmin &&
                !string.IsNullOrWhiteSpace(user.PendingPasswordHash) &&
                user.PendingPasswordRequestedAt.HasValue,
            PendingPasswordRequestedAtDisplay = user.PendingPasswordRequestedAt is DateTimeOffset pwReqUtc
                ? KokuTime.ToManila(pwReqUtc.UtcDateTime).ToString("MMM d, yyyy · h:mm tt")
                : null,
            PendingEnrollmentChange = pendingEnrollment,
            RoleLabel = roleLabel,
            AccountStatus = user.AccountStatus,
            IsAdmin = effectiveIsAdmin,
            TotalCoursesCount = subjects.Count,
            EnrolledCount = options.Count(o => o.IsEnrolled),
            StudentNumberForm = new RequestStudentNumberChangeViewModel
            {
                RequestedStudentNumber = effectiveIsAdmin ? string.Empty : (user.PendingStudentNumber ?? string.Empty)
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
                  (u.PendingStudentNumber == requested &&
                   u.AccountStatus != "REMOVED" &&
                   u.AccountStatus != "REJECTED")));

        if (inUse)
        {
            return new SettingsOperationResult(
                Succeeded: false,
                ErrorField: nameof(RequestStudentNumberChangeViewModel.RequestedStudentNumber),
                ErrorMessage: $"Student Number '{requested}' is already registered or has a pending request.");
        }

        var isAdmin = await userManager.IsInRoleAsync(user, Roles.Admin);
        if (isAdmin)
        {
            // Class President / Admin updates apply directly (no redundant self-approval queue).
            var setUserNameResult = await userManager.SetUserNameAsync(user, requested);
            if (!setUserNameResult.Succeeded)
            {
                return new SettingsOperationResult(
                    Succeeded: false,
                    ErrorField: nameof(RequestStudentNumberChangeViewModel.RequestedStudentNumber),
                    ErrorMessage: string.Join(" ", setUserNameResult.Errors.Select(e => e.Description)));
            }

            user.StudentID = requested;
            user.PendingStudentNumber = null;
            user.PendingStudentNumberRequestedAt = null;

            var directUpdate = await userManager.UpdateAsync(user);
            if (!directUpdate.Succeeded)
            {
                return new SettingsOperationResult(
                    Succeeded: false,
                    ErrorField: nameof(RequestStudentNumberChangeViewModel.RequestedStudentNumber),
                    ErrorMessage: string.Join(" ", directUpdate.Errors.Select(e => e.Description)));
            }

            await userManager.UpdateSecurityStampAsync(user);
            await signInManager.RefreshSignInAsync(user);

            return new SettingsOperationResult(Succeeded: true, AppliedImmediately: true);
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

        return new SettingsOperationResult(Succeeded: true, AppliedImmediately: false);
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

        var isAdmin = await userManager.IsInRoleAsync(user, Roles.Admin);

        var availableCodes = await dbContext.Subjects
            .AsNoTracking()
            .Where(s => !s.IsArchived && (s.CourseFolder == null || !s.CourseFolder.IsArchived))
            .OrderBy(s => s.CourseCode)
            .Select(s => s.CourseCode)
            .ToListAsync();

        var validation = EnrollmentChangeRequestStore.ValidateSelection(
            model.EnrollmentStatus,
            model.SelectedSubjects,
            availableCodes,
            isAdmin);

        if (!validation.IsValid)
        {
            return new SettingsOperationResult(
                Succeeded: false,
                ErrorField: validation.ErrorField,
                ErrorMessage: validation.ErrorMessage);
        }

        var requestedStanding = validation.IsIrregular
            ? RegisterViewModel.Irregular
            : RegisterViewModel.Regular;

        var currentRows = await dbContext.StudentSubjects
            .Where(ss => ss.UserId == userId)
            .ToListAsync();

        var availableSet = new HashSet<string>(availableCodes, StringComparer.OrdinalIgnoreCase);
        var currentActiveCodes = currentRows
            .Where(r => availableSet.Contains(r.CourseCode))
            .Select(r => r.CourseCode)
            .ToList();

        if (!isAdmin)
        {
            if (!EnrollmentChangeRequestStore.HasActualChange(
                    user.EnrollmentStatus,
                    currentActiveCodes,
                    requestedStanding,
                    validation.TargetCodes))
            {
                return new SettingsOperationResult(
                    Succeeded: false,
                    ErrorField: nameof(UpdateEnrollmentsViewModel.SelectedSubjects),
                    ErrorMessage: "No changes detected. Update your standing or selected courses before submitting a request.");
            }

            var payload = new EnrollmentChangeRequestStore.PendingEnrollmentPayload(
                Standing: requestedStanding,
                Courses: validation.TargetCodes.OrderBy(c => c, StringComparer.OrdinalIgnoreCase).ToList(),
                RequestedAt: timeProvider.GetUtcNow());

            var serialized = EnrollmentChangeRequestStore.Serialize(payload);
            var existingToken = await dbContext.UserTokens.FirstOrDefaultAsync(t =>
                t.UserId == userId &&
                t.LoginProvider == EnrollmentChangeRequestStore.LoginProvider &&
                t.Name == EnrollmentChangeRequestStore.TokenName);

            if (existingToken is null)
            {
                dbContext.UserTokens.Add(new IdentityUserToken<string>
                {
                    UserId = userId,
                    LoginProvider = EnrollmentChangeRequestStore.LoginProvider,
                    Name = EnrollmentChangeRequestStore.TokenName,
                    Value = serialized
                });
            }
            else
            {
                existingToken.Value = serialized;
            }

            await dbContext.SaveChangesAsync();
            return new SettingsOperationResult(
                Succeeded: true,
                AppliedImmediately: false,
                ReconciledToRegular: validation.ReconciledToRegular);
        }

        // Admin applies enrollment standing changes immediately (preserving archived course history).
        var currentSet = currentRows
            .Select(r => r.CourseCode)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var toRemove = currentRows
            .Where(r => availableSet.Contains(r.CourseCode) && !validation.TargetCodes.Contains(r.CourseCode))
            .ToList();

        var toAdd = validation.TargetCodes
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

        user.EnrollmentStatus = requestedStanding;

        var staleToken = await dbContext.UserTokens.FirstOrDefaultAsync(t =>
            t.UserId == userId &&
            t.LoginProvider == EnrollmentChangeRequestStore.LoginProvider &&
            t.Name == EnrollmentChangeRequestStore.TokenName);
        if (staleToken is not null)
        {
            dbContext.UserTokens.Remove(staleToken);
        }

        await dbContext.SaveChangesAsync();

        return new SettingsOperationResult(
            Succeeded: true,
            AppliedImmediately: true,
            ReconciledToRegular: validation.ReconciledToRegular);
    }

    public async Task<SettingsOperationResult> CancelEnrollmentChangeAsync(string userId)
    {
        var existingToken = await dbContext.UserTokens.FirstOrDefaultAsync(t =>
            t.UserId == userId &&
            t.LoginProvider == EnrollmentChangeRequestStore.LoginProvider &&
            t.Name == EnrollmentChangeRequestStore.TokenName);

        if (existingToken is not null)
        {
            dbContext.UserTokens.Remove(existingToken);
            await dbContext.SaveChangesAsync();
        }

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
