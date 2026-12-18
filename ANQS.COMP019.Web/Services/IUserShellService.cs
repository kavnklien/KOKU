using System.Security.Claims;
using ANQS.COMP019.Web.Models;

namespace ANQS.COMP019.Web.Services;

/// <summary>
/// Builds the authenticated sidebar/header shell model from Identity claims and KokuDb counts.
/// </summary>
public interface IUserShellService
{
    Task<UserShell> BuildShellAsync(ClaimsPrincipal principal, UserRole? roleOverride = null);
}
