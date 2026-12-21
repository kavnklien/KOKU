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

    // POST: /Admin/RemoveMember
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveMember(string userId)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await adminService.RemoveMemberAsync(userId, adminId);

        if (WantsJson())
        {
            return result.Succeeded
                ? Ok(new { succeeded = true })
                : BadRequest(new { succeeded = false, error = result.ErrorMessage });
        }

        if (result.Succeeded)
        {
            TempData["RosterSuccess"] = "Member removed from this section.";
        }
        else
        {
            TempData["RosterError"] = result.ErrorMessage;
        }

        return RedirectToAction("Index", "Roster");
    }

    // POST: /Admin/ApproveStudentNumberChange
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveStudentNumberChange(string userId)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await adminService.ApproveStudentNumberChangeAsync(userId, adminId);

        if (WantsJson())
        {
            return result.Succeeded
                ? Ok(new { succeeded = true, studentNumber = result.UpdatedStudentNumber })
                : BadRequest(new { succeeded = false, error = result.ErrorMessage });
        }

        if (result.Succeeded)
        {
            TempData["RosterSuccess"] = $"Student Number updated to {result.UpdatedStudentNumber}.";
        }
        else
        {
            TempData["RosterError"] = result.ErrorMessage;
        }

        return RedirectToAction("Index", "Roster");
    }

    // POST: /Admin/RejectStudentNumberChange
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectStudentNumberChange(string userId)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await adminService.RejectStudentNumberChangeAsync(userId, adminId);

        if (WantsJson())
        {
            return result.Succeeded
                ? Ok(new { succeeded = true })
                : BadRequest(new { succeeded = false, error = result.ErrorMessage });
        }

        if (result.Succeeded)
        {
            TempData["RosterSuccess"] = "Student Number change request rejected.";
        }
        else
        {
            TempData["RosterError"] = result.ErrorMessage;
        }

        return RedirectToAction("Index", "Roster");
    }

    // POST: /Admin/ApprovePasswordChange
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApprovePasswordChange(string userId)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await adminService.ApprovePasswordChangeAsync(userId, adminId);

        if (WantsJson())
        {
            return result.Succeeded
                ? Ok(new { succeeded = true })
                : BadRequest(new { succeeded = false, error = result.ErrorMessage });
        }

        if (result.Succeeded)
        {
            TempData["RosterSuccess"] = "Password change approved and applied.";
        }
        else
        {
            TempData["RosterError"] = result.ErrorMessage;
        }

        return RedirectToAction("Index", "Roster");
    }

    // POST: /Admin/RejectPasswordChange
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectPasswordChange(string userId)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await adminService.RejectPasswordChangeAsync(userId, adminId);

        if (WantsJson())
        {
            return result.Succeeded
                ? Ok(new { succeeded = true })
                : BadRequest(new { succeeded = false, error = result.ErrorMessage });
        }

        if (result.Succeeded)
        {
            TempData["RosterSuccess"] = "Password change request rejected.";
        }
        else
        {
            TempData["RosterError"] = result.ErrorMessage;
        }

        return RedirectToAction("Index", "Roster");
    }

    // POST: /Admin/ApproveEnrollmentChange
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveEnrollmentChange(string userId)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await adminService.ApproveEnrollmentChangeAsync(userId, adminId);

        if (WantsJson())
        {
            return result.Succeeded
                ? Ok(new
                {
                    succeeded = true,
                    standing = result.UpdatedStanding,
                    courses = result.UpdatedCourses ?? []
                })
                : BadRequest(new { succeeded = false, error = result.ErrorMessage });
        }

        if (result.Succeeded)
        {
            TempData["RosterSuccess"] = "Enrollment standing and courses updated.";
        }
        else
        {
            TempData["RosterError"] = result.ErrorMessage;
        }

        return RedirectToAction("Index", "Roster");
    }

    // POST: /Admin/RejectEnrollmentChange
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectEnrollmentChange(string userId)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await adminService.RejectEnrollmentChangeAsync(userId, adminId);

        if (WantsJson())
        {
            return result.Succeeded
                ? Ok(new { succeeded = true })
                : BadRequest(new { succeeded = false, error = result.ErrorMessage });
        }

        if (result.Succeeded)
        {
            TempData["RosterSuccess"] = "Course and standing change request rejected.";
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
