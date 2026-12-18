using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;

namespace ANQS.COMP019.Web.Services;

public interface ICalendarService
{
    Task<IReadOnlyList<Calendar>> GetVisibleEntriesAsync(
        string userId);

    Task<Calendar?> GetVisibleEntryAsync(
        int calendarId,
        string userId);

    Task<Calendar> CreateAsync(
        CalendarInputModel model,
        string userId);

    Task<Calendar?> UpdateAsync(
        int calendarId,
        CalendarInputModel model,
        string userId);

    Task<bool> ArchiveAsync(
        int calendarId,
        string userId);
}