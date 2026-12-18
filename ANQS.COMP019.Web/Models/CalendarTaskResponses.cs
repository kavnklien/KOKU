using ANQS.COMP019.Web.Models.Entities;
using ANQS.COMP019.Web.Models.Enums;
using ANQS.COMP019.Web.Services;

namespace ANQS.COMP019.Web.Models;

// Response model for a calendar entry.
public record CalendarResponse(
    int CalendarID,
    string? CourseCode,
    string Title,
    string? Body,
    DateTime? Deadline,
    DateTime? StartTime,
    DateTime? EndTime,
    string? Link,
    bool IsArchived)
{
    public static CalendarResponse FromEntity(
        Calendar calendar)
    {
        return new CalendarResponse(
            calendar.CalendarID,
            calendar.CourseCode,
            calendar.Title,
            calendar.Body,
            AsUtc(calendar.Deadline),
            AsUtc(calendar.StartTime),
            AsUtc(calendar.EndTime),
            calendar.Link,
            calendar.IsArchived);
    }

    private static DateTime? AsUtc(DateTime? value)
    {
        return value.HasValue
            ? DateTime.SpecifyKind(
                value.Value,
                DateTimeKind.Utc)
            : null;
    }
}


// Response model for an individual student task.
public record ToDoResponse(
    int ToDoID,
    int? CalendarID,
    string Title,
    string? CourseCode,
    DateTime? Deadline,
    string Status,
    string Scope = "Class",
    string? Notes = null)
{
    public static ToDoResponse FromEntity(ToDo task)
    {
        var deadline = task.Calendar?.Deadline;
        var isPersonal = !task.CalendarID.HasValue || CalendarScheduleCodec.IsPersonalTask(task.Calendar);

        return new ToDoResponse(
            task.ToDoID,
            task.CalendarID,
            task.Calendar?.Title ??
                task.CustomTitle ??
                string.Empty,
            task.Calendar?.CourseCode,
            deadline.HasValue
                ? DateTime.SpecifyKind(
                    deadline.Value,
                    DateTimeKind.Utc)
                : null,
            task.Status.ToString(),
            isPersonal ? "Personal" : "Class",
            task.Calendar?.Body);
    }
}


// Response model for dashboard task counts.
public record ToDoSummaryResponse(
    int Total,
    int Pending,
    int Completed,
    int Missing)
{
    public static ToDoSummaryResponse FromTasks(
        IReadOnlyCollection<ToDo> tasks)
    {
        return new ToDoSummaryResponse(
            tasks.Count,

            tasks.Count(t =>
                t.Status == ToDoStatus.Pending),

            tasks.Count(t =>
                t.Status == ToDoStatus.Completed),

            tasks.Count(t =>
                t.Status == ToDoStatus.Missing));
    }
}