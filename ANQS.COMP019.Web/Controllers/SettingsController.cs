using System.Security.Claims;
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

    // POST: /Settings/RequestStudentNumberChange
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestStudentNumberChange(
        [Bind(Prefix = "StudentNumberForm")] RequestStudentNumberChangeViewModel form)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return RedirectToAction("Login", "Account");
        }

        if (!ModelState.IsValid)
        {
            return await RebuildIndexWithErrorsAsync(userId, studentNumberForm: form);
        }

        var result = await settingsService.RequestStudentNumberChangeAsync(userId, form);
        if (!result.Succeeded)
        {
            var key = string.IsNullOrEmpty(result.ErrorField)
                ? string.Empty
                : $"StudentNumberForm.{result.ErrorField}";
            ModelState.AddModelError(key, result.ErrorMessage ?? "Could not submit Student Number change request.");
            return await RebuildIndexWithErrorsAsync(userId, studentNumberForm: form);
        }

        TempData["SettingsSuccess"] = result.AppliedImmediately
            ? $"Student Number updated to '{form.RequestedStudentNumber}'."
            : $"Student Number change request to '{form.RequestedStudentNumber}' submitted for Class President approval.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Settings/CancelStudentNumberChange
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelStudentNumberChange()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return RedirectToAction("Login", "Account");
        }

        var result = await settingsService.CancelStudentNumberChangeAsync(userId);
        if (!result.Succeeded)
        {
            TempData["SettingsError"] = result.ErrorMessage ?? "Could not cancel request.";
        }
        else
        {
            TempData["SettingsSuccess"] = "Pending Student Number change request cancelled.";
        }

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
            return await RebuildIndexWithErrorsAsync(userId, enrollmentForm: form, openEnrollmentEditor: true);
        }

        var result = await settingsService.UpdateEnrollmentsAsync(userId, form);
        if (!result.Succeeded)
        {
            var key = string.IsNullOrEmpty(result.ErrorField)
                ? string.Empty
                : $"EnrollmentForm.{result.ErrorField}";
            ModelState.AddModelError(key, result.ErrorMessage ?? "Could not update enrolled courses.");
            TempData["SettingsError"] = result.ErrorMessage;
            return await RebuildIndexWithErrorsAsync(userId, enrollmentForm: form, openEnrollmentEditor: true);
        }

        TempData["SettingsSuccess"] = (result.AppliedImmediately, result.ReconciledToRegular) switch
        {
            (true, true) => "All active courses are selected, so your standing was updated to Regular (All Courses).",
            (true, false) => "Your enrolled courses have been updated.",
            (false, true) => "All active courses are selected, so your request was submitted as Regular (All Courses) for Class President approval.",
            (false, false) => "Course and standing change request submitted for Class President approval."
        };
        return RedirectToAction(nameof(Index));
    }

    // POST: /Settings/CancelEnrollmentChange
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelEnrollmentChange()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return RedirectToAction("Login", "Account");
        }

        var result = await settingsService.CancelEnrollmentChangeAsync(userId);
        if (!result.Succeeded)
        {
            TempData["SettingsError"] = result.ErrorMessage ?? "Could not cancel course change request.";
        }
        else
        {
            TempData["SettingsSuccess"] = "Pending course and standing change request cancelled.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> RebuildIndexWithErrorsAsync(
        string userId,
        RequestStudentNumberChangeViewModel? studentNumberForm = null,
        UpdateEnrollmentsViewModel? enrollmentForm = null,
        bool openEnrollmentEditor = false)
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
            PendingStudentNumber = model.PendingStudentNumber,
            PendingStudentNumberRequestedAt = model.PendingStudentNumberRequestedAt,
            HasPendingPasswordChange = model.HasPendingPasswordChange,
            PendingPasswordRequestedAtDisplay = model.PendingPasswordRequestedAtDisplay,
            PendingEnrollmentChange = model.PendingEnrollmentChange,
            OpenEnrollmentEditor = openEnrollmentEditor,
            RoleLabel = model.RoleLabel,
            AccountStatus = model.AccountStatus,
            IsAdmin = model.IsAdmin,
            TotalCoursesCount = model.TotalCoursesCount,
            EnrolledCount = model.EnrolledCount,
            StudentNumberForm = studentNumberForm ?? model.StudentNumberForm,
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
