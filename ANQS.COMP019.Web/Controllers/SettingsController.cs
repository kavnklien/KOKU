using System.Security.Claims;
using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ANQS.COMP019.Web.Controllers;

[Authorize(Policy = "ActiveUser")]
public sealed class SettingsController(
    ISettingsService settingsService,
    IUserShellService userShellService) : Controller
{
    // GET: /Settings
    [HttpGet("/Settings")]
    [HttpGet("/Settings/Index")]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return RedirectToAction("Login", "Account");
        }

        var shell = await userShellService.BuildShellAsync(User);
        var model = await settingsService.GetSettingsAsync(userId, shell.IsAdmin);
        if (model is null)
        {
            return RedirectToAction("Login", "Account");
        }

        SetPageChrome(shell);
        return View(model);
    }

    // POST: /Settings/UpdateUsername
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateUsername(
        [Bind(Prefix = "UsernameForm")] UpdateUsernameViewModel form)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return RedirectToAction("Login", "Account");
        }

        if (!ModelState.IsValid)
        {
            return await RebuildIndexWithErrorsAsync(userId, usernameForm: form);
        }

        var result = await settingsService.UpdateUsernameAsync(userId, form);
        if (!result.Succeeded)
        {
            var key = string.IsNullOrEmpty(result.ErrorField)
                ? string.Empty
                : $"UsernameForm.{result.ErrorField}";
            ModelState.AddModelError(key, result.ErrorMessage ?? "Could not update username.");
            return await RebuildIndexWithErrorsAsync(userId, usernameForm: form);
        }

        TempData["SettingsSuccess"] = $"Username updated to '{form.UserName}'.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Settings/UpdateEnrollments
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateEnrollments(
        [Bind(Prefix = "EnrollmentForm")] UpdateEnrollmentsViewModel form)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return RedirectToAction("Login", "Account");
        }

        if (!ModelState.IsValid)
        {
            return await RebuildIndexWithErrorsAsync(userId, enrollmentForm: form);
        }

        var result = await settingsService.UpdateEnrollmentsAsync(userId, form);
        if (!result.Succeeded)
        {
            var key = string.IsNullOrEmpty(result.ErrorField)
                ? string.Empty
                : $"EnrollmentForm.{result.ErrorField}";
            ModelState.AddModelError(key, result.ErrorMessage ?? "Could not update enrolled courses.");
            TempData["SettingsError"] = result.ErrorMessage;
            return await RebuildIndexWithErrorsAsync(userId, enrollmentForm: form);
        }

        TempData["SettingsSuccess"] = "Your enrolled courses have been updated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> RebuildIndexWithErrorsAsync(
        string userId,
        UpdateUsernameViewModel? usernameForm = null,
        UpdateEnrollmentsViewModel? enrollmentForm = null)
    {
        var shell = await userShellService.BuildShellAsync(User);
        var model = await settingsService.GetSettingsAsync(userId, shell.IsAdmin);
        if (model is null)
        {
            return RedirectToAction("Login", "Account");
        }

        var rebuilt = new SettingsPageViewModel
        {
            FullName = model.FullName,
            StudentID = model.StudentID,
            RoleLabel = model.RoleLabel,
            AccountStatus = model.AccountStatus,
            IsAdmin = model.IsAdmin,
            TotalCoursesCount = model.TotalCoursesCount,
            EnrolledCount = model.EnrolledCount,
            UsernameForm = usernameForm ?? model.UsernameForm,
            EnrollmentForm = enrollmentForm ?? model.EnrollmentForm,
            AvailableSubjects = model.AvailableSubjects
        };

        SetPageChrome(shell);
        return View(nameof(Index), rebuilt);
    }

    private void SetPageChrome(UserShell shell)
    {
        ViewData["Shell"] = shell;
        ViewData["Active"] = "Settings";
        ViewData["Title"] = "Settings";
    }
}
