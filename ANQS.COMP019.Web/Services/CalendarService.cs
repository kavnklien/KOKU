using System.ComponentModel.DataAnnotations;
using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace ANQS.COMP019.Web.Services;

public class CalendarService(
    ApplicationDbContext dbContext, TimeProvider timeProvider) : ICalendarService
{
    // ==================================================
    // READ OPERATIONS
    // ==================================================

    // Construct a query containing visible calendar entries.
    private IQueryable<Calendar> GetVisibleEntriesQuery(
        string userId)
    {
        return dbContext.Calendars
            .AsNoTracking()
            .Include(c => c.User)

            // Require an approved and active account.
            .Where(c => dbContext.Users.Any(u =>
                u.Id == userId &&
                u.IsApproved &&
                u.AccountStatus == "ACTIVE"))

            // Exclude archived entries and private personal-task backing rows.
            .Where(c => !c.IsArchived && c.Link != CalendarScheduleCodec.PersonalTaskLink)

            // Include general events, enrolled subjects, and all section entries for Admins/Officers.
            .Where(c =>
                c.CourseCode == null ||
                dbContext.StudentSubjects.Any(ss =>
                    ss.UserId == userId &&
                    ss.CourseCode == c.CourseCode) ||
                (from ur in dbContext.UserRoles
                 join r in dbContext.Roles on ur.RoleId equals r.Id
                 where ur.UserId == userId &&
                       (r.Name == Roles.Admin || r.Name == Roles.Officer)
                 select ur.UserId).Any());
    }

    // Retrieve all visible calendar entries.
    public async Task<IReadOnlyList<Calendar>>
        GetVisibleEntriesAsync(string userId)
    {
        return await GetVisibleEntriesQuery(userId)
            .OrderBy(c => (c.StartTime ?? c.Deadline) == null)
            .ThenBy(c => c.StartTime ?? c.Deadline)
            .ThenBy(c => c.CalendarID)
            .ToListAsync();
    }

    // Retrieve one visible calendar entry.
    public async Task<Calendar?> GetVisibleEntryAsync(
        int calendarId,
        string userId)
    {
        return await GetVisibleEntriesQuery(userId)
            .FirstOrDefaultAsync(c =>
                c.CalendarID == calendarId);
    }


    // ==================================================
    // AUTHORIZATION
    // ==================================================

    // Check whether the user can manage calendar entries and whether they hold the Admin role.
    private async Task<(bool CanManage, bool IsAdmin)> GetManagerRoleAsync(
        string userId)
    {
        var roleNames = await (
            from user in dbContext.Users.AsNoTracking()
            join userRole in dbContext.UserRoles.AsNoTracking()
                on user.Id equals userRole.UserId
            join role in dbContext.Roles.AsNoTracking()
                on userRole.RoleId equals role.Id
            where user.Id == userId
                && user.IsApproved
                && user.AccountStatus == "ACTIVE"
                && (role.Name == Roles.Admin ||
                    role.Name == Roles.Officer)
            select role.Name)
            .ToListAsync();

        if (roleNames.Count == 0)
        {
            return (false, false);
        }

        var isAdmin = roleNames.Any(r =>
            string.Equals(r, Roles.Admin, StringComparison.OrdinalIgnoreCase));

        return (true, isAdmin);
    }

    // Reject unauthorized calendar management requests and return whether the caller is an Admin.
    private async Task<bool> EnsureCanManageCalendarAsync(
        string userId)
    {
        var (canManage, isAdmin) = await GetManagerRoleAsync(userId);
        if (!canManage)
        {
            throw new UnauthorizedAccessException(
                "Only approved and active administrators " +
                "or officers can manage calendar entries.");
        }

        return isAdmin;
    }

    // Check whether the specified user holds the Admin role.
    private Task<bool> IsUserAdminAsync(string userId) =>
        (from userRole in dbContext.UserRoles.AsNoTracking()
         join role in dbContext.Roles.AsNoTracking()
             on userRole.RoleId equals role.Id
         where userRole.UserId == userId && role.Name == Roles.Admin
         select userRole.UserId)
            .AnyAsync();

    // Admins can modify any entry; Class Officers can only modify entries they created (never Admin-authored entries).
    private async Task EnsureCanModifyCalendarAsync(
        string actingUserId,
        bool actingIsAdmin,
        Calendar calendar)
    {
        if (actingIsAdmin)
        {
            return;
        }

        var authorIsAdmin = await IsUserAdminAsync(calendar.UserId);
        if (authorIsAdmin ||
            !string.Equals(actingUserId, calendar.UserId, StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException(
                "Class Officers can only modify calendar entries they created.");
        }
    }


    // ==================================================
    // SHARED INPUT VALIDATION
    // ==================================================

    private async Task ValidateAndApplyInputAsync(
        Calendar calendar,
        CalendarInputModel model)
    {
        // Validate data annotations.
        Validator.ValidateObject(
            model,
            new ValidationContext(model),
            validateAllProperties: true);

        // Normalize and validate the title.
        var title = model.Title.Trim();

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ValidationException(
                "Calendar title is required.");
        }

        // Require a starting time or deadline.
        if (model.StartTime is null &&
            model.Deadline is null)
        {
            throw new ValidationException(
                "A start time or deadline is required.");
        }

        // An end time requires a starting time.
        if (model.EndTime is not null &&
            model.StartTime is null)
        {
            throw new ValidationException(
                "An end time requires a start time.");
        }

        // Validate chronological order.
        if (model.StartTime.HasValue &&
            model.EndTime.HasValue &&
            model.EndTime.Value < model.StartTime.Value)
        {
            throw new ValidationException(
                "The end time cannot precede the start time.");
        }

        // Normalize the optional course code ("General" maps to null / section-wide).
        var trimmedCourse = model.CourseCode?.Trim();
        var courseCode =
            string.IsNullOrWhiteSpace(trimmedCourse) ||
            string.Equals(trimmedCourse, "General", StringComparison.OrdinalIgnoreCase)
                ? null
                : trimmedCourse.ToUpperInvariant();

        // Validate and retrieve the stored course code.
        if (courseCode is not null)
        {
            var existingCourseCode = await dbContext.Subjects
                .Where(s => s.CourseCode == courseCode)
                .Select(s => s.CourseCode)
                .SingleOrDefaultAsync();

            if (existingCourseCode is null)
            {
                throw new ValidationException(
                    "The selected subject does not exist.");
            }

            courseCode = existingCourseCode;
        }

        // Prevent changing the subject scope when existing
        // student tasks already reference this calendar entry.
        if (calendar.CalendarID != 0 &&
            !string.Equals(
                calendar.CourseCode,
                courseCode,
                StringComparison.OrdinalIgnoreCase))
        {
            var hasAssociatedTasks =
                await dbContext.ToDos.AnyAsync(t =>
                    t.CalendarID == calendar.CalendarID);

            if (hasAssociatedTasks)
            {
                throw new ValidationException(
                    "The subject cannot be changed because " +
                    "student tasks are already associated " +
                    "with this calendar entry.");
            }
        }

        // Normalize the optional link.
        var link = string.IsNullOrWhiteSpace(model.Link)
            ? null
            : model.Link.Trim();

        // Accept only valid HTTP or HTTPS links.
        if (link is not null &&
            (!Uri.TryCreate(link, UriKind.Absolute, out var uri) ||
             (uri.Scheme != Uri.UriSchemeHttp &&
              uri.Scheme != Uri.UriSchemeHttps) ||
             string.IsNullOrWhiteSpace(uri.Host)))
        {
            throw new ValidationException(
                "Enter a valid HTTP or HTTPS link.");
        }

        // Apply validated values to the calendar entity.
        calendar.Title = title;

        calendar.Body =
            string.IsNullOrWhiteSpace(model.Body)
                ? null
                : model.Body.Trim();

        calendar.CourseCode = courseCode;

        calendar.Deadline = model.Deadline?.UtcDateTime;
        calendar.StartTime = model.StartTime?.UtcDateTime;
        calendar.EndTime = model.EndTime?.UtcDateTime;

        calendar.Link = link;
    }


    // ==================================================
    // CREATE OPERATION
    // ==================================================

    public async Task<Calendar> CreateAsync(
        CalendarInputModel model,
        string userId)
    {
        // Verify management permissions.
        await EnsureCanManageCalendarAsync(userId);

        // Construct the new calendar entity.
        var calendar = new Calendar
        {
            UserId = userId,
            IsArchived = false,
            ArchivedAt = null
        };

        // Validate and apply the submitted information.
        await ValidateAndApplyInputAsync(calendar, model);

        // Insert the new record.
        dbContext.Calendars.Add(calendar);

        await dbContext.SaveChangesAsync();

        return calendar;
    }


    // ==================================================
    // UPDATE OPERATION
    // ==================================================

    public async Task<Calendar?> UpdateAsync(
        int calendarId,
        CalendarInputModel model,
        string userId)
    {
        // Verify management permissions.
        var actingIsAdmin = await EnsureCanManageCalendarAsync(userId);

        // Retrieve the existing, non-archived section calendar entry.
        var calendar = await dbContext.Calendars
            .FirstOrDefaultAsync(c =>
                c.CalendarID == calendarId &&
                !c.IsArchived &&
                c.Link != CalendarScheduleCodec.PersonalTaskLink);

        // The record does not exist or is archived.
        if (calendar is null)
        {
            return null;
        }

        // Enforce Admin/Officer ownership RBAC.
        await EnsureCanModifyCalendarAsync(userId, actingIsAdmin, calendar);

        // Validate and apply the updated information.
        await ValidateAndApplyInputAsync(calendar, model);

        // Persist the modifications.
        await dbContext.SaveChangesAsync();

        return calendar;
    }


    // ==================================================
    // ARCHIVE OPERATION
    // ==================================================

    public async Task<bool> ArchiveAsync(
        int calendarId,
        string userId)
    {
        // Verify management permissions.
        var actingIsAdmin = await EnsureCanManageCalendarAsync(userId);

        // Retrieve the existing section calendar record.
        var calendar = await dbContext.Calendars
            .FirstOrDefaultAsync(c =>
                c.CalendarID == calendarId &&
                c.Link != CalendarScheduleCodec.PersonalTaskLink);

        // The record does not exist.
        if (calendar is null)
        {
            return false;
        }

        // Enforce Admin/Officer ownership RBAC.
        await EnsureCanModifyCalendarAsync(userId, actingIsAdmin, calendar);

        // Avoid changing the original archival timestamp.
        if (calendar.IsArchived)
        {
            return true;
        }

        // Archive without permanently deleting the record.
        calendar.IsArchived = true;

        calendar.ArchivedAt = KokuTime.UtcNow(timeProvider);

        // Persist the archival changes.
        await dbContext.SaveChangesAsync();

        return true;
    }
}