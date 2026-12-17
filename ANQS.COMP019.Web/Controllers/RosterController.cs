using ANQS.COMP019.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ANQS.COMP019.Web.Controllers;

// TODO: add [Authorize(Roles = "Admin,Officer")] once ASP.NET Core Identity is wired. The Student redirect below
// is a server-side check, but real authorization must come from Identity role claims.
//
// TODO (backend handoff): every mutation endpoint added here (approve, reject, assign/remove officer, reset password)
// must carry [Authorize(Roles = "Admin")] and [ValidateAntiForgeryToken], and re-check the caller's role server-side.
// Index stays read-only and open to Admin and Officer.
public class RosterController : Controller
{
    // Release / production default: least privilege.
    private UserShell _shell = UserShell.ForRole(UserRole.Student);

#if DEBUG
    private const string RoleCookie = "koku_role";
#endif

    public override void OnActionExecuting(ActionExecutingContext context)
    {
#if DEBUG
        // DEV ONLY: same ?role=Admin|Officer|Student preview resolver as HomeController. Compiled out of
        // Release builds, so roles cannot be switched via the URL in production. In production,
        // authorization is enforced server-side by ASP.NET Core Identity role claims
        // ([Authorize(Roles = "Admin,Officer")]), and UserShell is built from the signed-in user's claims.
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

    // GET /Roster, /Roster/Index, /Roster?filter=pending
    // Explicit routes: the default route's action default is "Login", so plain /Roster would 404 without them.
    [HttpGet("/Roster")]
    [HttpGet("/Roster/Index")]
    public IActionResult Index(string? filter)
    {
        // Students never see the roster (matches the sidebar rule). Redirect instead of showing an error page.
        if (_shell.Role == UserRole.Student)
            return RedirectToAction("Index", "Home");

        ViewData["Active"] = "Roster";
        ViewData["Title"] = "Section Roster";

        // TODO: Replace CreateMock with live KokuDb / UserManager<ApplicationUser> queries.
        // Officers must only ever receive Full Name, Role, and Enrollment Standing (RA 10173): keep that
        // redaction in the query/projection, not just in the view.
        return View(RosterViewModel.CreateMock(_shell, filter));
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