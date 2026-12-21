using ANQS.COMP019.Web.Models;

namespace ANQS.COMP019.Web.Services;

public sealed record AdminActionResult(
    bool Succeeded,
    string? ErrorMessage = null);

public sealed record TempPasswordResetResult(
    bool Succeeded,
    string? TemporaryPassword = null,
    string? ErrorMessage = null);

public sealed record StudentNumberChangeActionResult(
    bool Succeeded,
    string? UpdatedStudentNumber = null,
    string? ErrorMessage = null);

public sealed record EnrollmentChangeActionResult(
    bool Succeeded,
    string? UpdatedStanding = null,
    IReadOnlyList<string>? UpdatedCourses = null,
    string? ErrorMessage = null);

/// <summary>
/// Encapsulates Section Roster queries and Admin-only account approval, role, and password reset operations.
/// </summary>
public interface IAdminService
{
    Task<RosterViewModel> GetRosterAsync(UserShell shell, string currentUserId, string? filter);

    Task<AdminActionResult> ApproveStudentAsync(string targetUserId, string actingAdminId);

    Task<AdminActionResult> RejectStudentAsync(string targetUserId, string actingAdminId);

    Task<AdminActionResult> SetOfficerRoleAsync(
        string targetUserId,
        bool makeOfficer,
        string? officerPosition,
        string actingAdminId);

    Task<TempPasswordResetResult> ResetTemporaryPasswordAsync(string targetUserId, string actingAdminId);

    Task<AdminActionResult> RemoveMemberAsync(string targetUserId, string actingAdminId);

    Task<StudentNumberChangeActionResult> ApproveStudentNumberChangeAsync(string targetUserId, string actingAdminId);

    Task<AdminActionResult> RejectStudentNumberChangeAsync(string targetUserId, string actingAdminId);

    Task<AdminActionResult> ApprovePasswordChangeAsync(string targetUserId, string actingAdminId);

    Task<AdminActionResult> RejectPasswordChangeAsync(string targetUserId, string actingAdminId);

    Task<EnrollmentChangeActionResult> ApproveEnrollmentChangeAsync(string targetUserId, string actingAdminId);

    Task<AdminActionResult> RejectEnrollmentChangeAsync(string targetUserId, string actingAdminId);
}
