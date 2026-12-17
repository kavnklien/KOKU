using ANQS.COMP019.Web.Models;

namespace ANQS.COMP019.Web.Services;

public sealed record SettingsOperationResult(
    bool Succeeded,
    string? ErrorField = null,
    string? ErrorMessage = null);

/// <summary>
/// Manages user profile customization (UserName) and self-service course enrollments.
/// </summary>
public interface ISettingsService
{
    Task<SettingsPageViewModel?> GetSettingsAsync(string userId, bool isAdmin);

    Task<SettingsOperationResult> UpdateUsernameAsync(string userId, UpdateUsernameViewModel model);

    Task<SettingsOperationResult> UpdateEnrollmentsAsync(string userId, UpdateEnrollmentsViewModel model);
}
