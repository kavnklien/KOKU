using System.Security.Claims;
using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ANQS.COMP019.Web.Controllers;

/// <summary>
/// Admin-only endpoints for approving registrations, assigning Class Officers, and issuing temporary password resets.
/// </summary>
[Authorize(Policy = "ActiveUser", Roles = Roles.Admin)]
public sealed class AdminController(IAdminService adminService) : Controller
{
    // GET: /Admin
    [HttpGet]
    public IActionResult Index() => RedirectToAction("Index", "Roster");

    // POST: /Admin/Approve
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(string userId)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await adminService.ApproveStudentAsync(userId, adminId);

        if (WantsJson())
        {
            return result.Succeeded
                ? Ok(new { succeeded = true })
                : BadRequest(new { succeeded = false, error = result.ErrorMessage });
        }

        if (result.Succeeded)
        {
            TempData["RosterSuccess"] = "Account approved.";
        }
        else
        {
            TempData["RosterError"] = result.ErrorMessage;
        }

        return RedirectToAction("Index", "Roster", new { filter = "pending" });
    }

    // POST: /Admin/Reject
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(string userId)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await adminService.RejectStudentAsync(userId, adminId);

        if (WantsJson())
        {
            return result.Succeeded
                ? Ok(new { succeeded = true })
                : BadRequest(new { succeeded = false, error = result.ErrorMessage });
        }

        if (result.Succeeded)
        {
            TempData["RosterSuccess"] = "Registration request rejected.";
        }
        else
        {
            TempData["RosterError"] = result.ErrorMessage;
        }

        return RedirectToAction("Index", "Roster", new { filter = "pending" });
    }

    // POST: /Admin/SetOfficerRole
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetOfficerRole(
        string userId,
        bool makeOfficer,
        string? officerPosition = null)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await adminService.SetOfficerRoleAsync(
            userId,
            makeOfficer,
            officerPosition,
            adminId);

        var savedPosition = makeOfficer
            ? (string.IsNullOrWhiteSpace(officerPosition) ? null : officerPosition.Trim())
            : null;

        if (WantsJson())
        {
            return result.Succeeded
                ? Ok(new { succeeded = true, isOfficer = makeOfficer, officerPosition = savedPosition })
                : BadRequest(new { succeeded = false, error = result.ErrorMessage });
        }

        if (result.Succeeded)
        {
            TempData["RosterSuccess"] = makeOfficer
                ? "Assigned Class Officer role."
                : "Removed Class Officer role.";
        }
        else
        {
            TempData["RosterError"] = result.ErrorMessage;
        }

        return RedirectToAction("Index", "Roster");
    }

    // POST: /Admin/ResetPassword
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(string userId)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await adminService.ResetTemporaryPasswordAsync(userId, adminId);

        if (WantsJson())
        {
            return result.Succeeded
                ? Ok(new { succeeded = true, temporaryPassword = result.TemporaryPassword })
                : BadRequest(new { succeeded = false, error = result.ErrorMessage });
        }

        if (result.Succeeded)
        {
            TempData["RosterTempPassword"] = result.TemporaryPassword;
        }
        else
        {
            TempData["RosterError"] = result.ErrorMessage;
        }

        return RedirectToAction("Index", "Roster");
    }

    private bool WantsJson() =>
        string.Equals(Request.Headers.XRequestedWith, "XMLHttpRequest", StringComparison.OrdinalIgnoreCase) ||
        Request.Headers.Accept.Any(a =>
            a is not null && a.Contains("application/json", StringComparison.OrdinalIgnoreCase));
}
