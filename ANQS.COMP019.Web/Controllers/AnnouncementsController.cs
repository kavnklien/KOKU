using ANQS.COMP019.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ANQS.COMP019.Web.Controllers;

// NOTE: Mirror any class-level [Authorize] used by RosterController/HomeController here.
// TODO (backend handoff): wire [HttpPost] Create/Edit/TogglePin/Delete with
// [Authorize(Roles = "Admin,Officer")] and [ValidateAntiForgeryToken], mapping ExpiresAt to
// Announcement.AnnouncementExpiration. Enforce RBAC server-side on every mutation:
// Admin can Pin/Edit/Delete any post; Officer can only Pin/Edit/Delete their own posts
// (announcement.UserId == currentUserId && !authorIsAdmin — never Admin-authored posts).
public class AnnouncementsController : Controller
{
    // Release / production default: least privilege.
    private UserShell _shell = UserShell.ForRole(UserRole.Student);

#if DEBUG
    private const string RoleCookie = "koku_role";
#endif

    public override void OnActionExecuting(ActionExecutingContext context)
    {
#if DEBUG
        // DEV ONLY: same ?role=Admin|Officer|Student preview resolver + cookie as HomeController and RosterController.
        // Compiled out of Release builds so roles cannot be switched via query string in production.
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
        else
#endif
        {
            // TODO: Replace with signed-in user's claims (FullName, StudentNumber, Role, badge counts).
            var role = User.IsInRole("Admin")
                ? UserRole.Admin
                : User.IsInRole("Officer")
                    ? UserRole.Officer
                    : UserRole.Student;
            _shell = UserShell.ForRole(role);
        }

        ViewData["Shell"] = _shell;
        base.OnActionExecuting(context);
    }

    // TODO: Replace AnnouncementSeedStore with live KokuDb queries and wire [HttpPost] Create/Edit/TogglePin/Delete
    // with [Authorize(Roles = "Admin,Officer")] and [ValidateAntiForgeryToken].
    // The Create/Edit form in _AnnouncementModals.cshtml already renders @Html.AntiForgeryToken() and uses
    // model-binding-friendly field names (Id, Title, Tag, Body, Priority, IsPinned, ExpiresAt).
    [HttpGet("/Announcements")]
    [HttpGet("/Announcements/Index")]
    public IActionResult Index()
    {
        ViewData["Active"] = "Announcements";
        ViewData["Title"] = "Announcements";

        var now = DateTimeOffset.Now;
        var items = AnnouncementSeedStore.GetForRole(_shell.Role, now);

#if DEBUG
        // Day-1 empty state preview (localhost only): /Announcements?empty=1
        if (IsLocalHost() && Request.Query["empty"] == "1")
        {
            items = new List<AnnouncementBoardItem>();
        }
#endif

        var model = new AnnouncementsViewModel
        {
            Role = _shell.Role,
            CurrentUserName = _shell.FullName,
            Items = items
        };

        return View(model);
    }

#if DEBUG
    private bool IsLocalHost()
    {
        var host = Request.Host.Host;
        return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
            || host == "127.0.0.1";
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
