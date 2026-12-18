using System.Globalization;
using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
using ANQS.COMP019.Web.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ANQS.COMP019.Web.Services;

/// <summary>
/// Implements EF Core announcement CRUD, subject-scoped LINQ visibility, and Admin/Officer RBAC.
/// </summary>
public sealed class AnnouncementService(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    TimeProvider timeProvider) : IAnnouncementService
{
    public async Task<AnnouncementsViewModel> GetBoardAsync(
        string userId,
        UserRole effectiveRole,
        string currentUserName)
    {
        var includeExpired = effectiveRole is UserRole.Admin or UserRole.Officer;
        var feed = await LoadFeedAsync(userId, effectiveRole, includeExpired);

        var visibleCourses = effectiveRole == UserRole.Student
            ? feed.EnrolledCourses
            : feed.AllCourses;

        var filterTags = new List<string>(visibleCourses.Count + 2) { "All", "General" };
        filterTags.AddRange(visibleCourses);

        var availableSubjects = new List<string>(feed.AllCourses.Count + 1) { "General" };
        availableSubjects.AddRange(feed.AllCourses);

        return new AnnouncementsViewModel
        {
            Role = effectiveRole,
            CurrentUserId = userId,
            CurrentUserName = currentUserName,
            AvailableSubjects = availableSubjects,
            FilterTags = filterTags,
            Items = feed.Items
        };
    }

    public async Task<DashboardAnnouncementsData> GetDashboardDataAsync(
        string userId,
        UserRole effectiveRole)
    {
        var feed = await LoadFeedAsync(userId, effectiveRole, includeExpired: false);

        var userStatus = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.EnrollmentStatus)
            .FirstOrDefaultAsync();

        var enrollmentStatus = string.Equals(userStatus, RegisterViewModel.Irregular, StringComparison.OrdinalIgnoreCase)
            ? RegisterViewModel.Irregular
            : RegisterViewModel.Regular;

        var visibleCourses = effectiveRole == UserRole.Student
            ? feed.EnrolledCourses
            : feed.AllCourses;

        var subjectFilters = new List<string>(visibleCourses.Count + 1) { "General" };
        subjectFilters.AddRange(visibleCourses);

        var modalSubjects = new List<string>(feed.AllCourses.Count + 1) { "General" };
        modalSubjects.AddRange(feed.AllCourses);

        return new DashboardAnnouncementsData(
            ActiveAnnouncements: feed.Items,
            SubjectFilters: subjectFilters,
            ModalSubjects: modalSubjects,
            EnrollmentStatus: enrollmentStatus,
            EnrolledSubjects: feed.EnrolledCourses,
            TotalSubjectCount: feed.AllCourses.Count);
    }

    public async Task<AnnouncementActionResult> CreateAsync(
        string actingUserId,
        AnnouncementInputModel input)
    {
        var auth = await AuthorizeManagerAsync(actingUserId);
        if (!auth.Allowed)
        {
            return new AnnouncementActionResult(false, auth.Message, StatusCode: auth.StatusCode);
        }

        var tagValidation = await ResolveCourseCodeAsync(input.Tag);
        if (!tagValidation.Valid)
        {
            return new AnnouncementActionResult(
                false,
                tagValidation.ErrorMessage!,
                StatusCode: 400,
                ErrorField: nameof(input.Tag));
        }

        var nowUtc = KokuTime.UtcNow(timeProvider);
        var expiryValidation = ParseExpirationUtc(input.ExpiresAt, nowUtc);
        if (!expiryValidation.Valid)
        {
            return new AnnouncementActionResult(
                false,
                expiryValidation.ErrorMessage!,
                StatusCode: 400,
                ErrorField: nameof(input.ExpiresAt));
        }

        var entity = new Announcement
        {
            UserId = actingUserId,
            CourseCode = tagValidation.CourseCode,
            Title = input.Title.Trim(),
            Body = input.Body.Trim(),
            IsPinned = input.IsPinned,
            UrgencyLevel = ParseUrgency(input.Priority),
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc,
            AnnouncementExpiration = expiryValidation.ExpirationUtc
        };

        dbContext.Announcements.Add(entity);
        await dbContext.SaveChangesAsync();

        var item = MapBoardItem(entity, auth.ActingUser!, auth.IsAdmin, actingUserId, viewerRole: auth.IsAdmin ? UserRole.Admin : UserRole.Officer);
        var activeCount = await CountActiveAnnouncementsAsync(nowUtc);

        return new AnnouncementActionResult(
            Succeeded: true,
            Message: "Announcement posted.",
            Item: item,
            ActiveCount: activeCount);
    }

    public async Task<AnnouncementActionResult> EditAsync(
        string actingUserId,
        AnnouncementInputModel input)
    {
        var auth = await AuthorizeManagerAsync(actingUserId);
        if (!auth.Allowed)
        {
            return new AnnouncementActionResult(false, auth.Message, StatusCode: auth.StatusCode);
        }

        var entity = await dbContext.Announcements
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.AnnouncementID == input.Id);

        if (entity is null)
        {
            return new AnnouncementActionResult(false, "Announcement not found.", StatusCode: 404);
        }

        var authorIsAdmin = await IsUserAdminAsync(entity.UserId);
        if (!CanModifyEntity(actingUserId, auth.IsAdmin, entity.UserId, authorIsAdmin))
        {
            return new AnnouncementActionResult(
                false,
                "Class Officers can only edit their own announcements.",
                StatusCode: 403);
        }

        var tagValidation = await ResolveCourseCodeAsync(input.Tag);
        if (!tagValidation.Valid)
        {
            return new AnnouncementActionResult(
                false,
                tagValidation.ErrorMessage!,
                StatusCode: 400,
                ErrorField: nameof(input.Tag));
        }

        var nowUtc = KokuTime.UtcNow(timeProvider);
        var wasExpired = entity.AnnouncementExpiration.HasValue && entity.AnnouncementExpiration.Value <= nowUtc;

        var expiryValidation = ParseExpirationUtc(input.ExpiresAt, nowUtc);
        if (!expiryValidation.Valid)
        {
            return new AnnouncementActionResult(
                false,
                expiryValidation.ErrorMessage!,
                StatusCode: 400,
                ErrorField: nameof(input.ExpiresAt));
        }

        entity.Title = input.Title.Trim();
        entity.Body = input.Body.Trim();
        entity.CourseCode = tagValidation.CourseCode;
        entity.IsPinned = input.IsPinned;
        entity.UrgencyLevel = ParseUrgency(input.Priority);
        entity.AnnouncementExpiration = expiryValidation.ExpirationUtc;
        entity.UpdatedAt = nowUtc;

        await dbContext.SaveChangesAsync();

        var viewerRole = auth.IsAdmin ? UserRole.Admin : UserRole.Officer;
        var item = MapBoardItem(entity, entity.User, authorIsAdmin, actingUserId, viewerRole);
        var activeCount = await CountActiveAnnouncementsAsync(nowUtc);
        var isNowActive = !entity.AnnouncementExpiration.HasValue || entity.AnnouncementExpiration.Value > nowUtc;
        var message = wasExpired && isNowActive ? "Announcement reposted." : "Announcement updated.";

        return new AnnouncementActionResult(
            Succeeded: true,
            Message: message,
            Item: item,
            ActiveCount: activeCount);
    }

    public async Task<AnnouncementActionResult> TogglePinAsync(
        string actingUserId,
        int announcementId)
    {
        var auth = await AuthorizeManagerAsync(actingUserId);
        if (!auth.Allowed)
        {
            return new AnnouncementActionResult(false, auth.Message, StatusCode: auth.StatusCode);
        }

        var entity = await dbContext.Announcements
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.AnnouncementID == announcementId);

        if (entity is null)
        {
            return new AnnouncementActionResult(false, "Announcement not found.", StatusCode: 404);
        }

        var authorIsAdmin = await IsUserAdminAsync(entity.UserId);
        if (!CanModifyEntity(actingUserId, auth.IsAdmin, entity.UserId, authorIsAdmin))
        {
            return new AnnouncementActionResult(
                false,
                "Class Officers can only pin or unpin their own announcements.",
                StatusCode: 403);
        }

        var nowUtc = KokuTime.UtcNow(timeProvider);
        entity.IsPinned = !entity.IsPinned;
        entity.UpdatedAt = nowUtc;
        await dbContext.SaveChangesAsync();

        var viewerRole = auth.IsAdmin ? UserRole.Admin : UserRole.Officer;
        var item = MapBoardItem(entity, entity.User, authorIsAdmin, actingUserId, viewerRole);
        var activeCount = await CountActiveAnnouncementsAsync(nowUtc);

        return new AnnouncementActionResult(
            Succeeded: true,
            Message: entity.IsPinned ? "Announcement pinned." : "Announcement unpinned.",
            Item: item,
            ActiveCount: activeCount);
    }

    public async Task<AnnouncementActionResult> DeleteAsync(
        string actingUserId,
        int announcementId)
    {
        var auth = await AuthorizeManagerAsync(actingUserId);
        if (!auth.Allowed)
        {
            return new AnnouncementActionResult(false, auth.Message, StatusCode: auth.StatusCode);
        }

        var entity = await dbContext.Announcements
            .FirstOrDefaultAsync(a => a.AnnouncementID == announcementId);

        if (entity is null)
        {
            return new AnnouncementActionResult(false, "Announcement not found.", StatusCode: 404);
        }

        var authorIsAdmin = await IsUserAdminAsync(entity.UserId);
        if (!CanModifyEntity(actingUserId, auth.IsAdmin, entity.UserId, authorIsAdmin))
        {
            return new AnnouncementActionResult(
                false,
                "Class Officers can only delete their own announcements.",
                StatusCode: 403);
        }

        dbContext.Announcements.Remove(entity);
        await dbContext.SaveChangesAsync();

        var activeCount = await CountActiveAnnouncementsAsync(KokuTime.UtcNow(timeProvider));
        return new AnnouncementActionResult(
            Succeeded: true,
            Message: "Announcement deleted.",
            ActiveCount: activeCount);
    }

    private sealed record FeedData(
        List<AnnouncementBoardItem> Items,
        IReadOnlyList<string> AllCourses,
        IReadOnlyList<string> EnrolledCourses);

    private async Task<FeedData> LoadFeedAsync(
        string userId,
        UserRole effectiveRole,
        bool includeExpired)
    {
        var nowUtc = KokuTime.UtcNow(timeProvider);

        var allCourses = await dbContext.Subjects
            .AsNoTracking()
            .Where(s => !s.IsArchived && (s.CourseFolder == null || !s.CourseFolder.IsArchived))
            .OrderBy(s => s.CourseCode)
            .Select(s => s.CourseCode)
            .ToListAsync();

        var allEnrolledCourses = await dbContext.StudentSubjects
            .AsNoTracking()
            .Where(ss => ss.UserId == userId)
            .OrderBy(ss => ss.CourseCode)
            .Select(ss => ss.CourseCode)
            .ToListAsync();

        var activeEnrolledCourses = await dbContext.StudentSubjects
            .AsNoTracking()
            .Where(ss =>
                ss.UserId == userId &&
                !ss.Subject.IsArchived &&
                (ss.Subject.CourseFolder == null || !ss.Subject.CourseFolder.IsArchived))
            .OrderBy(ss => ss.CourseCode)
            .Select(ss => ss.CourseCode)
            .ToListAsync();

        IQueryable<Announcement> query = dbContext.Announcements
            .AsNoTracking()
            .Include(a => a.User);

        if (!includeExpired)
        {
            query = query.Where(a => a.AnnouncementExpiration == null || a.AnnouncementExpiration > nowUtc);
        }

        if (effectiveRole == UserRole.Student)
        {
            // Keep historical announcements visible even if their course/folder was later archived.
            query = query.Where(a => a.CourseCode == null || allEnrolledCourses.Contains(a.CourseCode));
        }

        var entities = await query
            .OrderByDescending(a => a.IsPinned)
            .ThenByDescending(a => a.UrgencyLevel)
            .ThenByDescending(a => a.CreatedAt)
            .ToListAsync();

        var adminIds = await (
            from ur in dbContext.UserRoles.AsNoTracking()
            join r in dbContext.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where r.Name == Roles.Admin
            select ur.UserId)
            .ToHashSetAsync(StringComparer.Ordinal);

        var items = entities
            .Select(a => MapBoardItem(
                a,
                a.User,
                authorIsAdmin: adminIds.Contains(a.UserId),
                viewerUserId: userId,
                viewerRole: effectiveRole))
            .ToList();

        return new FeedData(items, allCourses, activeEnrolledCourses);
    }

    private sealed record AuthCheckResult(
        bool Allowed,
        bool IsAdmin,
        int StatusCode,
        string Message,
        ApplicationUser? ActingUser);

    private async Task<AuthCheckResult> AuthorizeManagerAsync(string actingUserId)
    {
        if (string.IsNullOrWhiteSpace(actingUserId))
        {
            return new AuthCheckResult(false, false, 401, "Sign in to manage announcements.", null);
        }

        var actingUser = await userManager.FindByIdAsync(actingUserId);
        if (actingUser is null ||
            !actingUser.IsApproved ||
            !string.Equals(actingUser.AccountStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase))
        {
            return new AuthCheckResult(false, false, 403, "Your account is not active.", null);
        }

        var isAdmin = await userManager.IsInRoleAsync(actingUser, Roles.Admin);
        var isOfficer = await userManager.IsInRoleAsync(actingUser, Roles.Officer);

        if (!isAdmin && !isOfficer)
        {
            return new AuthCheckResult(false, false, 403, "Only Admins and Class Officers can manage announcements.", null);
        }

        return new AuthCheckResult(true, isAdmin, 200, string.Empty, actingUser);
    }

    private async Task<bool> IsUserAdminAsync(string userId) =>
        await (
            from ur in dbContext.UserRoles.AsNoTracking()
            join r in dbContext.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where ur.UserId == userId && r.Name == Roles.Admin
            select ur.UserId)
            .AnyAsync();

    private static bool CanModifyEntity(
        string actingUserId,
        bool actingIsAdmin,
        string authorId,
        bool authorIsAdmin)
    {
        if (actingIsAdmin)
        {
            return true;
        }

        if (authorIsAdmin)
        {
            return false;
        }

        return string.Equals(actingUserId, authorId, StringComparison.Ordinal);
    }

    private async Task<(bool Valid, string? CourseCode, string? ErrorMessage)> ResolveCourseCodeAsync(string? rawTag)
    {
        var trimmed = rawTag?.Trim() ?? string.Empty;
        if (trimmed.Length == 0 || string.Equals(trimmed, "General", StringComparison.OrdinalIgnoreCase))
        {
            return (true, null, null);
        }

        var normalized = trimmed.ToUpperInvariant();
        var exists = await dbContext.Subjects
            .AsNoTracking()
            .AnyAsync(s => s.CourseCode == normalized);

        return exists
            ? (true, normalized, null)
            : (false, null, "Selected subject does not exist in the course catalog.");
    }

    private static (bool Valid, DateTime? ExpirationUtc, string? ErrorMessage) ParseExpirationUtc(
        string? rawExpiresAt,
        DateTime nowUtc)
    {
        var trimmed = rawExpiresAt?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return (true, null, null);
        }

        DateTime utc;
        var hasExplicitOffset = trimmed.EndsWith("Z", StringComparison.OrdinalIgnoreCase)
            || trimmed.Contains('+')
            || (trimmed.Length > 10 && trimmed.LastIndexOf('-') > 7);

        if (hasExplicitOffset)
        {
            if (!DateTimeOffset.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dto))
            {
                return (false, null, "Enter a valid expiration date and time.");
            }

            utc = dto.UtcDateTime;
        }
        else
        {
            if (!DateTime.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.None, out var localDt))
            {
                return (false, null, "Enter a valid expiration date and time.");
            }

            utc = KokuTime.ConvertManilaLocalToUtc(DateTime.SpecifyKind(localDt, DateTimeKind.Unspecified));
        }

        if (utc <= nowUtc)
        {
            return (false, null, "Expiration date and time must be in the future.");
        }

        return (true, utc, null);
    }

    private static UrgencyLevel ParseUrgency(string? priority) =>
        string.Equals(priority?.Trim(), nameof(UrgencyLevel.Urgent), StringComparison.OrdinalIgnoreCase)
            ? UrgencyLevel.Urgent
            : UrgencyLevel.Normal;

    private async Task<int> CountActiveAnnouncementsAsync(DateTime nowUtc) =>
        await dbContext.Announcements.CountAsync(
            a => a.AnnouncementExpiration == null || a.AnnouncementExpiration > nowUtc);

    private static AnnouncementBoardItem MapBoardItem(
        Announcement entity,
        ApplicationUser? author,
        bool authorIsAdmin,
        string viewerUserId,
        UserRole viewerRole)
    {
        var authorName = author is null
            ? "Section Admin"
            : $"{author.FirstName} {author.LastName}".Trim();

        var canManage = viewerRole switch
        {
            UserRole.Admin => true,
            UserRole.Officer => !authorIsAdmin && string.Equals(entity.UserId, viewerUserId, StringComparison.Ordinal),
            _ => false
        };

        return new AnnouncementBoardItem
        {
            Id = entity.AnnouncementID,
            Title = entity.Title,
            Body = entity.Body,
            Tag = string.IsNullOrWhiteSpace(entity.CourseCode) ? "General" : entity.CourseCode,
            IsPinned = entity.IsPinned,
            IsUrgent = entity.UrgencyLevel == UrgencyLevel.Urgent,
            AuthorId = entity.UserId,
            AuthorName = string.IsNullOrEmpty(authorName) ? "Section Admin" : authorName,
            AuthorRole = authorIsAdmin ? "Admin" : "Officer",
            PostedAt = new DateTimeOffset(DateTime.SpecifyKind(entity.CreatedAt, DateTimeKind.Utc)),
            ExpiresAt = entity.AnnouncementExpiration.HasValue
                ? new DateTimeOffset(DateTime.SpecifyKind(entity.AnnouncementExpiration.Value, DateTimeKind.Utc))
                : null,
            CanManage = canManage
        };
    }
}
