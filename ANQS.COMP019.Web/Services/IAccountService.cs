using System.Security.Claims;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;

namespace ANQS.COMP019.Web.Services;

public enum LoginOutcome
{
    Success,
    MustChangePassword,
    Unapproved,
    Removed,
    InvalidCredentials,
    LockedOut
}

public sealed record LoginResult(LoginOutcome Outcome);

public sealed record RegisterResult(
    bool Succeeded,
    string? DuplicateField = null,
    IReadOnlyList<string>? Errors = null);

public sealed record ChangePasswordResult(
    bool Succeeded,
    bool QueuedForApproval = false,
    string? ErrorField = null,
    IReadOnlyList<string>? Errors = null);

/// <summary>
/// Encapsulates authentication, registration, enrollment persistence, and password management workflows.
/// </summary>
public interface IAccountService
{
    Task<LoginResult> LoginAsync(LoginViewModel model);

    Task<RegisterResult> RegisterAsync(RegisterViewModel model);

    Task<IReadOnlyList<SubjectOptionItem>> GetAvailableSubjectsAsync();

    Task<ChangePasswordResult> ChangePasswordAsync(string userId, ChangePasswordViewModel model);

    Task<ChangePasswordResult> CancelPasswordChangeRequestAsync(string userId);

    Task LogoutAsync();

    Task<ApplicationUser?> GetUserByPrincipalAsync(ClaimsPrincipal principal);
}
