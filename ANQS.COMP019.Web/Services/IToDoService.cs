using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;

namespace ANQS.COMP019.Web.Services;

public interface IToDoService
{
    Task<IReadOnlyList<ToDo>> GetMyTasksAsync(
        string userId);

    Task<ToDo?> GetMyTaskAsync(
        int toDoId,
        string userId);

    Task<ToDo> CreatePersonalAsync(
        PersonalTaskInputModel model,
        string userId);

    Task<ToDo?> UpdatePersonalAsync(
        int toDoId,
        PersonalTaskInputModel model,
        string userId);

    Task<bool> DeletePersonalAsync(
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