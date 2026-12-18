using ANQS.COMP019.Web.Models.Enums;

namespace ANQS.COMP019.Web.Services;

public static class ToDoStatusRules
{
    public static ToDoStatus GetEffectiveStatus(
        ToDoStatus storedStatus,
        DateTime? deadlineUtc,
        DateTime currentTimeUtc)
    {
        if (storedStatus == ToDoStatus.Completed)
        {
            return ToDoStatus.Completed;
        }

        if (deadlineUtc is null)
        {
            return storedStatus;
        }

        if (currentTimeUtc >= deadlineUtc.Value)
        {
            return ToDoStatus.Missing;
        }

        return ToDoStatus.Pending;
    }
}