using ANQS.COMP019.Web.Models;

namespace ANQS.COMP019.Web.Services;

public sealed record SettingsOperationResult(
    bool Succeeded,
    string? ErrorField = null,
    string? ErrorMessage = null);

/// <summary>
/// Manages Student Number change requests and self-service course enrollments.
/// </summary>
public interface ISettingsService
{
    Task<SettingsPageViewModel?> GetSettingsAsync(string userId, bool isAdmin);

    Task<SettingsOperationResult> RequestStudentNumberChangeAsync(
        string userId,
        RequestStudentNumberChangeViewModel model);

    Task<SettingsOperationResult> CancelStudentNumberChangeAsync(string userId);

    Task<SettingsOperationResult> UpdateEnrollmentsAsync(string userId, UpdateEnrollmentsViewModel model);
}
