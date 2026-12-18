using System.Security.Claims;
using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ANQS.COMP019.Web.Controllers;

[Authorize(Policy = "ActiveUser")]
public class AnnouncementsController(
    IUserShellService userShellService,
    IAnnouncementService announcementService) : Controller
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

    // GET: /Announcements, /Announcements/Index
    [HttpGet("/Announcements")]
    [HttpGet("/Announcements/Index")]
    public async Task<IActionResult> Index()
    {
        ViewData["Active"] = "Announcements";
        ViewData["Title"] = "Announcements";

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var model = await announcementService.GetBoardAsync(userId, _shell.Role, _shell.FullName);

#if DEBUG
        // Day-1 empty state preview (localhost only): /Announcements?empty=1
        if (IsLocalHost() && Request.Query["empty"] == "1")
        {
            model.Items = [];
        }
#endif

        return View(model);
    }

    // POST: /Announcements/Create
    [HttpPost]
    [Authorize(Policy = "ActiveUser", Roles = $"{Roles.Admin},{Roles.Officer}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AnnouncementInputModel input)
    {
        if (!ModelState.IsValid)
        {
            return ValidationErrorResponse();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await announcementService.CreateAsync(userId, input);
        return MutationResponse(result);
    }

    // POST: /Announcements/Edit
    [HttpPost]
    [Authorize(Policy = "ActiveUser", Roles = $"{Roles.Admin},{Roles.Officer}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(AnnouncementInputModel input)
    {
        if (!ModelState.IsValid)
        {
            return ValidationErrorResponse();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await announcementService.EditAsync(userId, input);
        return MutationResponse(result);
    }

    // POST: /Announcements/TogglePin
    [HttpPost]
    [Authorize(Policy = "ActiveUser", Roles = $"{Roles.Admin},{Roles.Officer}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePin(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await announcementService.TogglePinAsync(userId, id);
        return MutationResponse(result);
    }

    // POST: /Announcements/Delete
    [HttpPost]
    [Authorize(Policy = "ActiveUser", Roles = $"{Roles.Admin},{Roles.Officer}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await announcementService.DeleteAsync(userId, id);
        return MutationResponse(result);
    }

    private IActionResult ValidationErrorResponse()
    {
        var firstError = ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage)
            .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
            ?? "Check the announcement fields and try again.";

        var field = ModelState
            .FirstOrDefault(kv => kv.Value is { Errors.Count: > 0 })
            .Key;

        if (WantsJson())
        {
            return BadRequest(new { ok = false, error = firstError, field });
        }

        TempData["AnnouncementError"] = firstError;
        return RedirectToAction(nameof(Index));
    }

    private IActionResult MutationResponse(AnnouncementActionResult result)
    {
        if (WantsJson())
        {
            if (!result.Succeeded)
            {
                return StatusCode(result.StatusCode, new
                {
                    ok = false,
                    error = result.Message,
                    field = result.ErrorField
                });
            }

            return Ok(new
            {
                ok = true,
                message = result.Message,
                activeCount = result.ActiveCount,
                item = result.Item is null ? null : ToJsonItem(result.Item)
            });
        }

        if (result.Succeeded)
        {
            TempData["AnnouncementSuccess"] = result.Message;
        }
        else
        {
            TempData["AnnouncementError"] = result.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private static object ToJsonItem(AnnouncementBoardItem item) => new
    {
        id = item.Id,
        title = item.Title,
        body = item.Body,
        tag = item.Tag,
        pinned = item.IsPinned,
        urgent = item.IsUrgent,
        author = item.AuthorName,
        authorId = item.AuthorId,
        role = item.AuthorRole,
        ts = item.PostedAt,
        expiresAt = item.ExpiresAt,
        canManage = item.CanManage
    };

    private bool WantsJson() =>
        string.Equals(Request.Headers.XRequestedWith, "XMLHttpRequest", StringComparison.OrdinalIgnoreCase) ||
        Request.Headers.Accept.Any(a =>
            a is not null && a.Contains("application/json", StringComparison.OrdinalIgnoreCase));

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
