using System.ComponentModel.DataAnnotations;
using System.Data;
using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
using ANQS.COMP019.Web.Models.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ANQS.COMP019.Web.Services;

public class ToDoService(
    ApplicationDbContext dbContext, TimeProvider timeProvider) : IToDoService
{
    // ==================================================
    // OWNERSHIP AND ACCOUNT VALIDATION
    // ==================================================

    private IQueryable<ToDo> GetMyTasksQuery(
        string userId)
    {
        return dbContext.ToDos

            // Only retrieve tasks belonging to this user.
            .Where(t => t.UserId == userId)

            // Require an approved and active account.
            .Where(t => dbContext.Users.Any(u =>
                u.Id == userId &&
                u.IsApproved &&
                u.AccountStatus == "ACTIVE"))

            // Include standalone tasks, owner personal tasks, creator class deadlines,
            // and eligible enrolled calendar-linked tasks.
            .Where(t =>
                t.CalendarID == null ||

                (t.Calendar != null &&
                 !t.Calendar.IsArchived &&

                 (t.Calendar.Link == CalendarScheduleCodec.PersonalTaskLink ||
                  t.Calendar.UserId == userId ||
                  t.Calendar.CourseCode == null ||

                  dbContext.StudentSubjects.Any(ss =>
                      ss.UserId == userId &&
                      ss.CourseCode ==
                          t.Calendar.CourseCode))));
    }


    // ==================================================
    // MANAGEMENT AUTHORIZATION
    // ==================================================

    private async Task EnsureCanManageTasksAsync(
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

        if (!await authorizedUser.AnyAsync())
        {
            throw new UnauthorizedAccessException(
                "Only approved and active administrators " +
                "or officers can assign official tasks.");
        }
    }


    // ==================================================
    // READ OPERATIONS
    // ==================================================

    public async Task<IReadOnlyList<ToDo>> GetMyTasksAsync(
        string userId)
    {
        var tasks = await GetMyTasksQuery(userId)
            .AsNoTracking()
            .Include(t => t.Calendar)
                .ThenInclude(c => c!.User)
            .OrderBy(t => t.ToDoID)
            .ToListAsync();

        // Use one consistent time for all retrieved tasks.
        var currentTimeUtc = KokuTime.UtcNow(timeProvider);

        foreach (var task in tasks)
        {
            task.Status = ToDoStatusRules.GetEffectiveStatus(
                task.Status,
                task.Calendar?.Deadline,
                currentTimeUtc);
        }

        return tasks;
    }

    public async Task<ToDo?> GetMyTaskAsync(
        int toDoId,
        string userId)
    {
        var task = await GetMyTasksQuery(userId)
            .AsNoTracking()
            .Include(t => t.Calendar)
                .ThenInclude(c => c!.User)
            .FirstOrDefaultAsync(t =>
                t.ToDoID == toDoId);

        if (task is null)
        {
            return null;
        }

        task.Status = ToDoStatusRules.GetEffectiveStatus(
            task.Status,
            task.Calendar?.Deadline,
            KokuTime.UtcNow(timeProvider));

        return task;
    }


    // ==================================================
    // PERSONAL TASK CRUD (PERSISTED PER USER)
    // ==================================================

    private async Task EnsureActiveUserAsync(string userId)
    {
        var isActive = await dbContext.Users
            .AsNoTracking()
            .AnyAsync(u =>
                u.Id == userId &&
                u.IsApproved &&
                u.AccountStatus == "ACTIVE");

        if (!isActive)
        {
            throw new UnauthorizedAccessException(
                "Only approved and active users can manage personal tasks.");
        }
    }

    private async Task<(string Title, string? CourseCode, DateTime? DeadlineUtc, string? Notes)>
        ValidatePersonalInputAsync(PersonalTaskInputModel model)
    {
        Validator.ValidateObject(
            model,
            new ValidationContext(model),
            validateAllProperties: true);

        var title = model.Title.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ValidationException("Task title is required.");
        }

        var rawCourse = model.CourseCode?.Trim();
        string? courseCode = null;
        if (!string.IsNullOrWhiteSpace(rawCourse) &&
            !string.Equals(rawCourse, "General", StringComparison.OrdinalIgnoreCase))
        {
            var normalized = rawCourse.ToUpperInvariant();
            var existingCourseCode = await dbContext.Subjects
                .AsNoTracking()
                .Where(s => s.CourseCode == normalized)
                .Select(s => s.CourseCode)
                .SingleOrDefaultAsync();

            if (existingCourseCode is null)
            {
                throw new ValidationException("The selected subject does not exist.");
            }

            courseCode = existingCourseCode;
        }

        var notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim();
        var deadlineUtc = model.DueAt?.UtcDateTime;

        return (title, courseCode, deadlineUtc, notes);
    }

    public async Task<ToDo> CreatePersonalAsync(
        PersonalTaskInputModel model,
        string userId)
    {
        await EnsureActiveUserAsync(userId);
        var (title, courseCode, deadlineUtc, notes) = await ValidatePersonalInputAsync(model);

        var backingCalendar = new Calendar
        {
            UserId = userId,
            CourseCode = courseCode,
            Title = title,
            Body = notes,
            Deadline = deadlineUtc,
            StartTime = null,
            EndTime = null,
            Link = CalendarScheduleCodec.PersonalTaskLink,
            IsArchived = false,
            ArchivedAt = null
        };

        var task = new ToDo
        {
            UserId = userId,
            Calendar = backingCalendar,
            CustomTitle = null,
            Status = ToDoStatus.Pending
        };

        dbContext.Calendars.Add(backingCalendar);
        dbContext.ToDos.Add(task);
        await dbContext.SaveChangesAsync();

        task.Status = ToDoStatusRules.GetEffectiveStatus(
            task.Status,
            task.Calendar?.Deadline,
            KokuTime.UtcNow(timeProvider));

        return task;
    }

    public async Task<ToDo?> UpdatePersonalAsync(
        int toDoId,
        PersonalTaskInputModel model,
        string userId)
    {
        await EnsureActiveUserAsync(userId);

        var task = await dbContext.ToDos
            .Include(t => t.Calendar)
            .FirstOrDefaultAsync(t =>
                t.ToDoID == toDoId &&
                t.UserId == userId);

        if (task is null)
        {
            return null;
        }

        if (task.CalendarID.HasValue &&
            (task.Calendar is null ||
             task.Calendar.IsArchived ||
             !CalendarScheduleCodec.IsPersonalTask(task.Calendar) ||
             !string.Equals(task.Calendar.UserId, userId, StringComparison.Ordinal)))
        {
            throw new UnauthorizedAccessException(
                "Only personal tasks can be edited through this endpoint.");
        }

        var (title, courseCode, deadlineUtc, notes) = await ValidatePersonalInputAsync(model);

        if (task.Calendar is null)
        {
            var backingCalendar = new Calendar
            {
                UserId = userId,
                CourseCode = courseCode,
                Title = title,
                Body = notes,
                Deadline = deadlineUtc,
                Link = CalendarScheduleCodec.PersonalTaskLink,
                IsArchived = false
            };

            dbContext.Calendars.Add(backingCalendar);
            task.Calendar = backingCalendar;
            task.CustomTitle = null;
        }
        else
        {
            task.Calendar.Title = title;
            task.Calendar.CourseCode = courseCode;
            task.Calendar.Deadline = deadlineUtc;
            task.Calendar.Body = notes;
        }

        await dbContext.SaveChangesAsync();

        task.Status = ToDoStatusRules.GetEffectiveStatus(
            task.Status,
            task.Calendar?.Deadline,
            KokuTime.UtcNow(timeProvider));

        return task;
    }

    public async Task<bool> DeletePersonalAsync(
        int toDoId,
        string userId)
    {
        await EnsureActiveUserAsync(userId);

        var task = await dbContext.ToDos
            .Include(t => t.Calendar)
            .FirstOrDefaultAsync(t =>
                t.ToDoID == toDoId &&
                t.UserId == userId);

        if (task is null)
        {
            return false;
        }

        if (task.CalendarID.HasValue &&
            (task.Calendar is null ||
             !CalendarScheduleCodec.IsPersonalTask(task.Calendar) ||
             !string.Equals(task.Calendar.UserId, userId, StringComparison.Ordinal)))
        {
            throw new UnauthorizedAccessException(
                "Only personal tasks can be deleted through this endpoint.");
        }

        if (task.Calendar is not null)
        {
            task.Calendar.IsArchived = true;
            task.Calendar.ArchivedAt = KokuTime.UtcNow(timeProvider);
        }

        dbContext.ToDos.Remove(task);
        await dbContext.SaveChangesAsync();
        return true;
    }


    // ==================================================
    // TASK COMPLETION
    // ==================================================

    // Open tasks derive Missing from the current deadline at read time.
    public async Task<bool> ReopenAsync(int toDoId, string userId)
    {
        var rows = await GetMyTasksQuery(userId)
            .Where(t => t.ToDoID == toDoId)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(t => t.Status, ToDoStatus.Pending));
        return rows > 0;
    }

    public async Task<bool> CompleteAsync(
        int toDoId,
        string userId)
    {
        var taskQuery = GetMyTasksQuery(userId)
            .Where(t => t.ToDoID == toDoId);

        var affectedRows = await taskQuery
            .Where(t =>
                t.Status == ToDoStatus.Pending ||
                t.Status == ToDoStatus.Missing)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    t => t.Status,
                    ToDoStatus.Completed));

        if (affectedRows > 0)
        {
            return true;
        }

        // Treat an already completed task as successful.
        return await taskQuery.AnyAsync(t =>
            t.Status == ToDoStatus.Completed);
    }


    // ==================================================
    // CALENDAR-BASED TASK ASSIGNMENT
    // ==================================================

    public async Task<int> AssignCalendarTasksAsync(
        int calendarId,
        string userId)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            // Begin a transaction to protect the assignment
            // operation against conflicting concurrent changes.
            await using var transaction =
                await dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            // Verify the creator's permissions.
            await EnsureCanManageTasksAsync(userId);

            // Concurrent requests can both read an empty task set before either
            // inserts. Serialize assignment per calendar across application instances.
            // Commit or rollback automatically releases the transaction-owned lock.
            var resource = $"Koku:AssignCalendarTasks:{calendarId}";
            var lockResult = new SqlParameter(
                "@lockResult", SqlDbType.Int) { Direction = ParameterDirection.Output };

            await dbContext.Database.ExecuteSqlAsync($"""
                EXEC {lockResult} = sys.sp_getapplock
                    @Resource = {resource},
                    @LockMode = 'Exclusive',
                    @LockOwner = 'Transaction',
                    @LockTimeout = 10000
                """);

            if (lockResult.Value is not int code || code < 0)
            {
                throw new DBConcurrencyException(
                    "Task assignment is busy. Try again shortly.");
            }

            // Retrieve the calendar entry.
            var calendar = await dbContext.Calendars
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.CalendarID == calendarId &&
                    !c.IsArchived &&
                    c.Link != CalendarScheduleCodec.PersonalTaskLink);

            if (calendar is null)
            {
                throw new KeyNotFoundException(
                    "The calendar entry does not exist " +
                    "or has been archived.");
            }

            // Require an explicit deadline for calendar tasks.
            if (calendar.Deadline is null)
            {
                throw new ValidationException(
                    "A calendar entry must have a deadline " +
                    "before student tasks can be assigned.");
            }

            // Identify approved and active class accounts.
            var eligibleUsers = dbContext.Users
                .Where(u =>
                    u.IsApproved &&
                    u.AccountStatus == "ACTIVE")

                // Include recognized class roles.
                .Where(u => dbContext.UserRoles.Any(ur =>
                    ur.UserId == u.Id &&
                    dbContext.Roles.Any(r =>
                        r.Id == ur.RoleId &&
                        (r.Name == Roles.Student ||
                         r.Name == Roles.Officer ||
                         r.Name == Roles.Admin))))

                // Filter by subject enrollment when applicable (always include the deadline creator
                // so an Admin/Officer creating a class deadline immediately sees it in their tracker).
                .Where(u =>
                    calendar.CourseCode == null ||
                    u.Id == calendar.UserId ||

                    dbContext.StudentSubjects.Any(ss =>
                        ss.UserId == u.Id &&
                        ss.CourseCode == calendar.CourseCode))

                // Exclude users who already received this task.
                .Where(u => !dbContext.ToDos.Any(t =>
                    t.UserId == u.Id &&
                    t.CalendarID == calendarId));

            // Retrieve the eligible Identity user IDs.
            var eligibleUserIds = await eligibleUsers
                .Select(u => u.Id)
                .ToListAsync();

            // Construct the new student task records.
            var tasks = eligibleUserIds
                .Select(id => new ToDo
                {
                    UserId = id,
                    CalendarID = calendarId,
                    CustomTitle = null,
                    Status = ToDoStatus.Pending
                })
                .ToList();

            // Insert the new tasks only when necessary.
            if (tasks.Count > 0)
            {
                dbContext.ToDos.AddRange(tasks);

                await dbContext.SaveChangesAsync();
            }

            // Complete the database transaction.
            await transaction.CommitAsync();

            return tasks.Count;
        });
    }
}