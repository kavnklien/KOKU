using ANQS.COMP019.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ANQS.COMP019.Web.Controllers;

public class HomeController : Controller
{
    // Release / production default: least privilege. Until ASP.NET Core Identity is wired, nobody is
    // promoted to Admin or Officer by anything the client sends.
    private UserShell _shell = UserShell.ForRole(UserRole.Student);

#if DEBUG
    private const string RoleCookie = "koku_role";
#endif

    public override void OnActionExecuting(ActionExecutingContext context)
    {
#if DEBUG
        // DEV ONLY: the ?role=Admin|Officer|Student preview switcher (query string + cookie) exists solely in
        // Debug builds on localhost so we can demo all three views before Identity is wired. It is compiled
        // out of Release builds, so roles cannot be switched via the URL in production. In production,
        // authorization is enforced server-side by ASP.NET Core Identity role claims
        // ([Authorize(Roles = "Admin,Officer")] on controllers/actions); the UserShell will then be built
        // from the signed-in user's claims instead.
        if (IsLocalHost())
        {
            var role = UserRole.Admin;

            if (TryParseRole(Request.Query["role"].ToString(), out var requested))
            {
                role = requested;
                Response.Cookies.Append(RoleCookie, role.ToString(), new CookieOptions
                {
                    HttpOnly = true,
                    IsEssential = true,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UtcNow.AddDays(1)
                });
            }
            else if (Request.Cookies.TryGetValue(RoleCookie, out var saved) && TryParseRole(saved, out var remembered))
            {
                role = remembered;
            }

            _shell = UserShell.ForRole(role);
        }
#endif

        ViewData["Shell"] = _shell;
        base.OnActionExecuting(context);
    }

    public IActionResult Index()
    {
        // TODO: Replace AnnouncementSeedStore / CreateMock with live KokuDb queries once backend wiring is complete.
        // Mirror the same RBAC rule on every mutation endpoint: Admin can Pin/Edit/Delete any announcement;
        // Officer can only Pin/Edit/Delete their own posts (never Admin-authored posts).
        return View(DashboardViewModel.CreateMock(_shell, DateTimeOffset.Now));
    }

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