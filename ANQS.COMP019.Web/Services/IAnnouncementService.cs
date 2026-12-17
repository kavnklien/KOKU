using ANQS.COMP019.Web.Models;

namespace ANQS.COMP019.Web.Services;

public sealed record AnnouncementActionResult(
    bool Succeeded,
    string Message,
    AnnouncementBoardItem? Item = null,
    int ActiveCount = 0,
    int StatusCode = 200,
    string? ErrorField = null);

public sealed record DashboardAnnouncementsData(
    IReadOnlyList<AnnouncementBoardItem> ActiveAnnouncements,
    IReadOnlyList<string> SubjectFilters,
    IReadOnlyList<string> ModalSubjects,
    string EnrollmentStatus,
    IReadOnlyList<string> EnrolledSubjects,
    int TotalSubjectCount);

/// <summary>
/// Handles asynchronous announcement queries, enrolled-subject filtering, and RBAC-protected CRUD.
/// </summary>
public interface IAnnouncementService
{
    Task<AnnouncementsViewModel> GetBoardAsync(
        string userId,
        UserRole effectiveRole,
        string currentUserName);

    Task<DashboardAnnouncementsData> GetDashboardDataAsync(
        string userId,
        UserRole effectiveRole);

    Task<AnnouncementActionResult> CreateAsync(
        string actingUserId,
        AnnouncementInputModel input);

    Task<AnnouncementActionResult> EditAsync(
        string actingUserId,
        AnnouncementInputModel input);

    Task<AnnouncementActionResult> TogglePinAsync(
        string actingUserId,
        int announcementId);

    Task<AnnouncementActionResult> DeleteAsync(
        string actingUserId,
        int announcementId);
}
