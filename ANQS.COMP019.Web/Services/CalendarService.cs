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

            // Require an approved and active account.
            .Where(c => dbContext.Users.Any(u =>
                u.Id == userId &&
                u.IsApproved &&
                u.AccountStatus == "ACTIVE"))

            // Exclude archived entries.
            .Where(c => !c.IsArchived)

            // Include general events and enrolled subjects.
            .Where(c =>
                c.CourseCode == null ||
                dbContext.StudentSubjects.Any(ss =>
                    ss.UserId == userId &&
                    ss.CourseCode == c.CourseCode));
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

    // Check whether the user can manage calendar entries.
    private async Task<bool> CanManageCalendarAsync(
        string userId)
    {
        var authorizedUser =
            from user in dbContext.Users
            join userRole in dbContext.UserRoles
                on user.Id equals userRole.UserId
            join role in dbContext.Roles
                on userRole.RoleId equals role.Id
            where user.Id == userId
                && user.IsApproved
                && user.AccountStatus == "ACTIVE"
                && (role.Name == Roles.Admin ||
                    role.Name == Roles.Officer)
            select user.Id;

        return await authorizedUser.AnyAsync();
    }

    // Reject unauthorized calendar management requests.
    private async Task EnsureCanManageCalendarAsync(
        string userId)
    {
        if (!await CanManageCalendarAsync(userId))
        {
            throw new UnauthorizedAccessException(
                "Only approved and active administrators " +
                "or officers can manage calendar entries.");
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

        // Normalize the optional course code.
        var courseCode =
            string.IsNullOrWhiteSpace(model.CourseCode)
                ? null
                : model.CourseCode.Trim();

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
        await EnsureCanManageCalendarAsync(userId);

        // Retrieve the existing, non-archived calendar entry.
        var calendar = await dbContext.Calendars
            .FirstOrDefaultAsync(c =>
                c.CalendarID == calendarId &&
                !c.IsArchived);

        // The record does not exist or is archived.
        if (calendar is null)
        {
            return null;
        }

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
        await EnsureCanManageCalendarAsync(userId);

        // Retrieve the existing calendar record.
        var calendar = await dbContext.Calendars
            .FirstOrDefaultAsync(c =>
                c.CalendarID == calendarId);

        // The record does not exist.
        if (calendar is null)
        {
            return false;
        }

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