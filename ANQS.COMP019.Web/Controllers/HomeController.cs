using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ANQS.COMP019.Web.Controllers;

[Authorize(Policy = "ActiveUser")]
public class HomeController(
    IUserShellService userShellService,
    TimeProvider timeProvider) : Controller
{
    private UserShell _shell = new();

#if DEBUG
    private const string RoleCookie = "koku_role";
#endif

    public override async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        _shell = await userShellService.BuildShellAsync(User);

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
                _shell = UserShell.ForRole(requested);
            }
            else if (Request.Cookies.TryGetValue(RoleCookie, out var saved) &&
                     TryParseRole(saved, out var remembered))
            {
                _shell = UserShell.ForRole(remembered);
            }
        }
#endif

        ViewData["Shell"] = _shell;
        await next();
    }

    public IActionResult Index()
    {
        // TODO: Replace AnnouncementSeedStore / CreateMock with live KokuDb queries once backend wiring is complete.
        // Mirror the same RBAC rule on every mutation endpoint: Admin can Pin/Edit/Delete any announcement;
        // Officer can only Pin/Edit/Delete their own posts (never Admin-authored posts).
        return View(DashboardViewModel.CreateMock(_shell, KokuTime.ManilaNow(timeProvider)));
    }

    [AllowAnonymous]
    public IActionResult Privacy() => View();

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
