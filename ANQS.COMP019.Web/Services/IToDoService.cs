using ANQS.COMP019.Web.Models.Entities;

namespace ANQS.COMP019.Web.Services;

public interface IToDoService
{
    Task<IReadOnlyList<ToDo>> GetMyTasksAsync(
        string userId);

    Task<ToDo?> GetMyTaskAsync(
        int toDoId,
        string userId);

    Task<bool> CompleteAsync(
        int toDoId,
        string userId);

    Task<bool> ReopenAsync(int toDoId, string userId);

    Task<int> AssignCalendarTasksAsync(
        int calendarId,
        string userId);
}