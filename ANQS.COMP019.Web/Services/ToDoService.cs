using System.ComponentModel.DataAnnotations;
using System.Data;
using ANQS.COMP019.Web.Data;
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

            // Include standalone tasks and eligible
            // calendar-linked tasks.
            .Where(t =>
                t.CalendarID == null ||

                (t.Calendar != null &&
                 !t.Calendar.IsArchived &&

                 (t.Calendar.CourseCode == null ||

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
                    !c.IsArchived);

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

                // Filter by subject enrollment when applicable.
                .Where(u =>
                    calendar.CourseCode == null ||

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