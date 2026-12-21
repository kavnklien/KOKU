using ANQS.COMP019.Web.Models;

namespace ANQS.COMP019.Web.Services;

public sealed record SettingsOperationResult(
    bool Succeeded,
    string? ErrorField = null,
    string? ErrorMessage = null,
    bool AppliedImmediately = true,
    bool ReconciledToRegular = false);

/// <summary>
/// Manages Student Number updates/requests and course enrollment standing workflows.
/// </summary>
public interface ISettingsService
{
    Task<SettingsPageViewModel?> GetSettingsAsync(string userId, bool isAdmin);

    Task<SettingsOperationResult> RequestStudentNumberChangeAsync(
        string userId,
        RequestStudentNumberChangeViewModel model);

    Task<SettingsOperationResult> CancelStudentNumberChangeAsync(string userId);

    Task<SettingsOperationResult> UpdateEnrollmentsAsync(string userId, UpdateEnrollmentsViewModel model);

    Task<SettingsOperationResult> CancelEnrollmentChangeAsync(string userId);
}
