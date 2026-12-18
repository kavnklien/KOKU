using System.Security.Claims;
using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ANQS.COMP019.Web.Controllers;

[Authorize(Policy = "ActiveUser")]
public class RosterController(
    IUserShellService userShellService,
    IAdminService adminService) : Controller
{
    private UserShell _shell = new();

#if DEBUG
    private const string RoleCookie = "koku_role";
#endif

    public override async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        UserRole? previewRole = null;

#if DEBUG
        // DEV ONLY: optional ?role=Admin|Officer|Student preview switcher on localhost Debug builds.
        if (IsLocalHost())
        {
            if (TryParseRole(Request.Query["role"].ToString(), out var requested))
            {
                Response.Cookies.Append(RoleCookie, requested.ToString(), new CookieOptions
                {
                    HttpOnly = true,
                    IsEssential = true,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UtcNow.AddDays(1)
                });
                previewRole = requested;
            }
            else if (Request.Cookies.TryGetValue(RoleCookie, out var saved) &&
                     TryParseRole(saved, out var remembered))
            {
                previewRole = remembered;
            }
        }
#endif

        _shell = await userShellService.BuildShellAsync(User, previewRole);
        ViewData["Shell"] = _shell;
        await next();
    }

    // GET /Roster, /Roster/Index, /Roster?filter=pending
    [HttpGet("/Roster")]
    [HttpGet("/Roster/Index")]
    public async Task<IActionResult> Index(string? filter)
    {
        // Enforce server-side Identity roles (Admin or Officer only), plus shell preview guard.
        if ((!User.IsInRole(Roles.Admin) && !User.IsInRole(Roles.Officer)) ||
            _shell.Role == UserRole.Student)
        {
            return RedirectToAction("Index", "Home");
        }

        ViewData["Active"] = "Roster";
        ViewData["Title"] = "Section Roster";

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var model = await adminService.GetRosterAsync(_shell, currentUserId, filter);
        return View(model);
    }

#if DEBUG
    private bool IsLocalHost()
    {
        var host = Request.Host.Host;
        return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) || host == "127.0.0.1";
    }

    private static bool TryParseRole(string? value, out UserRole role)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "admin": role = UserRole.Admin; return true;
            case "officer": role = UserRole.Officer; return true;
            case "student": role = UserRole.Student; return true;
            default: role = UserRole.Student; return false;
        }
    }
#endif
}
