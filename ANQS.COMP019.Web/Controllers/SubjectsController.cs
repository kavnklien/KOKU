using System.Security.Claims;
using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ANQS.COMP019.Web.Controllers;

[Authorize(Policy = "ActiveUser")]
public sealed class SubjectsController(
    ISubjectService subjectService,
    IUserShellService userShellService,
    IAuthorizationService authorizationService) : Controller
{
    // GET: /Subjects
    [HttpGet("/Subjects")]
    [HttpGet("/Subjects/Index")]
    public async Task<IActionResult> Index(string? tab = null, string? term = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var shell = await userShellService.BuildShellAsync(User);
        SetPageChrome(shell);

        if (User.IsInRole(Roles.Admin))
        {
            var adminModel = await subjectService.GetAdminCatalogAsync(tab, term);
            return View(adminModel);
        }

        var studentModel = await subjectService.GetStudentCoursesAsync(userId);
        return View(studentModel);
    }

    // ---------- Admin-Only Folder Write Actions ----------

    [HttpPost]
    [Authorize(Policy = "ActiveUser", Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateFolder(
        [Bind(Prefix = "NewFolder")] CreateCourseFolderViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["SubjectError"] = FirstModelError() ?? "Enter a valid section, academic year, and semester.";
            return RedirectToAction(nameof(Index));
        }

        var result = await subjectService.CreateFolderAsync(model);
        if (!result.Succeeded)
        {
            TempData["SubjectError"] = result.ErrorMessage ?? "Could not create course folder.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SubjectSuccess"] = $"Folder '{model.SectionName} · AY {model.AcademicYear} · {model.Semester}' created with a unique enrollment link.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = "ActiveUser", Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditFolder(EditCourseFolderViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["SubjectError"] = FirstModelError() ?? "Enter a valid section, academic year, and semester.";
            return RedirectToAction(nameof(Index));
        }

        var result = await subjectService.EditFolderAsync(model);
        if (!result.Succeeded)
        {
            TempData["SubjectError"] = result.ErrorMessage ?? "Could not update folder.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SubjectSuccess"] = $"Updated folder '{model.SectionName} · AY {model.AcademicYear} · {model.Semester}'.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = "ActiveUser", Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ArchiveFolder(int folderId)
    {
        var result = await subjectService.ArchiveFolderAsync(folderId);
        if (!result.Succeeded)
        {
            TempData["SubjectError"] = result.ErrorMessage ?? "Could not archive folder.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SubjectSuccess"] = "Folder archived and its share link was disabled. Historical announcements and tasks are preserved.";
        return RedirectToAction(nameof(Index), new { tab = "archived" });
    }

    [HttpPost]
    [Authorize(Policy = "ActiveUser", Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RestoreFolder(int folderId)
    {
        var result = await subjectService.RestoreFolderAsync(folderId);
        if (!result.Succeeded)
        {
            TempData["SubjectError"] = result.ErrorMessage ?? "Could not restore folder.";
            return RedirectToAction(nameof(Index), new { tab = "archived" });
        }

        TempData["SubjectSuccess"] = "Folder restored to Active courses. You can re-enable its share link whenever ready.";
        return RedirectToAction(nameof(Index), new { tab = "active" });
    }

    [HttpPost]
    [Authorize(Policy = "ActiveUser", Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleShareLink(int folderId, bool enabled)
    {
        var result = await subjectService.ToggleShareLinkAsync(folderId, enabled);
        if (!result.Succeeded)
        {
            TempData["SubjectError"] = result.ErrorMessage ?? "Could not update share link status.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SubjectSuccess"] = enabled
            ? "Enrollment link enabled."
            : "Enrollment link disabled. Anyone opening it will see an inactive status page.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = "ActiveUser", Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegenerateShareLink(int folderId)
    {
        var result = await subjectService.RegenerateShareLinkAsync(folderId);
        if (!result.Succeeded)
        {
            TempData["SubjectError"] = result.ErrorMessage ?? "Could not regenerate enrollment link.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SubjectSuccess"] = "Generated a new unique enrollment link. The previous link is now invalid.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = "ActiveUser", Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteFolder(int folderId)
    {
        var result = await subjectService.DeleteFolderAsync(folderId);
        if (!result.Succeeded)
        {
            TempData["SubjectError"] = result.ErrorMessage ?? "Could not delete folder.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SubjectSuccess"] = "Empty folder deleted.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Admin-Only Course Write Actions ----------

    [HttpPost]
    [Authorize(Policy = "ActiveUser", Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind(Prefix = "NewSubject")] CreateSubjectViewModel model)
    {
        model.InstructorName = string.IsNullOrWhiteSpace(model.InstructorName)
            ? null
            : model.InstructorName.Trim();

        if (!ModelState.IsValid)
        {
            TempData["SubjectError"] = FirstModelError() ?? "Enter a valid course code and course title.";
            return RedirectToAction(nameof(Index));
        }

        var result = await subjectService.CreateAsync(model);
        if (!result.Succeeded)
        {
            TempData["SubjectError"] = result.ErrorMessage ?? "Could not add course.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SubjectSuccess"] = $"Course '{model.CourseCode}' was added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = "ActiveUser", Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditSubjectViewModel model)
    {
        model.InstructorName = string.IsNullOrWhiteSpace(model.InstructorName)
            ? null
            : model.InstructorName.Trim();

        if (!ModelState.IsValid)
        {
            TempData["SubjectError"] = "Enter a valid course code and course title.";
            return RedirectToAction(nameof(Index));
        }

        var result = await subjectService.UpdateAsync(model);
        if (!result.Succeeded)
        {
            TempData["SubjectError"] = result.ErrorMessage ?? "Could not update course.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SubjectSuccess"] = $"Updated '{model.CourseCode}'.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = "ActiveUser", Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(string courseCode)
    {
        if (string.IsNullOrWhiteSpace(courseCode))
        {
            TempData["SubjectError"] = "Missing course code.";
            return RedirectToAction(nameof(Index));
        }

        var result = await subjectService.ArchiveAsync(courseCode);
        if (!result.Succeeded)
        {
            TempData["SubjectError"] = result.ErrorMessage ?? "Could not archive course.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SubjectSuccess"] = $"Archived course '{courseCode.Trim().ToUpperInvariant()}'. Existing announcements and tasks remain intact.";
        return RedirectToAction(nameof(Index), new { tab = "archived" });
    }

    [HttpPost]
    [Authorize(Policy = "ActiveUser", Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(string courseCode)
    {
        if (string.IsNullOrWhiteSpace(courseCode))
        {
            TempData["SubjectError"] = "Missing course code.";
            return RedirectToAction(nameof(Index), new { tab = "archived" });
        }

        var result = await subjectService.RestoreAsync(courseCode);
        if (!result.Succeeded)
        {
            TempData["SubjectError"] = result.ErrorMessage ?? "Could not restore course.";
            return RedirectToAction(nameof(Index), new { tab = "archived" });
        }

        TempData["SubjectSuccess"] = $"Restored course '{courseCode.Trim().ToUpperInvariant()}'.";
        return RedirectToAction(nameof(Index), new { tab = "active" });
    }

    [HttpPost]
    [Authorize(Policy = "ActiveUser", Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string courseCode)
    {
        if (string.IsNullOrWhiteSpace(courseCode))
        {
            TempData["SubjectError"] = "Missing course code.";
            return RedirectToAction(nameof(Index));
        }

        var result = await subjectService.DeleteAsync(courseCode);
        if (!result.Succeeded)
        {
            TempData["SubjectError"] = result.ErrorMessage ?? "Could not delete course.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SubjectSuccess"] = $"Removed course '{courseCode.Trim().ToUpperInvariant()}'.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Unique Student Folder Enrollment Link (/join/{slug}/{token} & legacy /Courses/Join/{token}) ----------

    [AllowAnonymous]
    [HttpGet("/join/{slug}/{token}", Name = "JoinFolderShort")]
    [HttpGet("/Courses/Join/{token}", Name = "JoinFolderLegacy")]
    public async Task<IActionResult> Join(string token, string? slug = null)
    {
        // Folder lookup resolves strictly by token so renaming a folder never breaks shared links.
        _ = slug;

        var isSignedIn = User.Identity?.IsAuthenticated == true;
        var userId = isSignedIn ? User.FindFirstValue(ClaimTypes.NameIdentifier) : null;
        var isActiveUser = false;

        if (isSignedIn && !string.IsNullOrWhiteSpace(userId))
        {
            var authResult = await authorizationService.AuthorizeAsync(User, null, "ActiveUser");
            isActiveUser = authResult.Succeeded;

            if (isActiveUser)
            {
                var shell = await userShellService.BuildShellAsync(User);
                ViewData["Shell"] = shell;
                ViewData["Active"] = "Subjects";
            }
        }

        ViewData["Title"] = "Join Course Folder";
        var model = await subjectService.GetJoinFolderAsync(token, userId, isActiveUser);
        return View("Join", model);
    }

    [Authorize(Policy = "ActiveUser")]
    [HttpPost("/join/{slug}/{token}")]
    [HttpPost("/Courses/Join/{token}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> JoinPost(
        string token,
        string enrollmentMode,
        List<string>? selectedCourseCodes,
        string? slug = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var result = await subjectService.JoinFolderAsync(token, userId, enrollmentMode, selectedCourseCodes);
        if (!result.Succeeded)
        {
            TempData["JoinError"] = result.ErrorMessage ?? "Could not complete enrollment.";
            return !string.IsNullOrWhiteSpace(slug)
                ? RedirectToRoute("JoinFolderShort", new { slug, token })
                : RedirectToRoute("JoinFolderLegacy", new { token });
        }

        if (result.AddedCount == 0 && result.SkippedCount > 0)
        {
            TempData["SubjectSuccess"] = "You are already enrolled in all selected courses for this folder.";
        }
        else if (result.SkippedCount > 0)
        {
            TempData["SubjectSuccess"] = $"Enrolled in {result.AddedCount} new course(s) ({result.SkippedCount} already enrolled).";
        }
        else
        {
            TempData["SubjectSuccess"] = $"Successfully enrolled in {result.AddedCount} course(s).";
        }

        return RedirectToAction(nameof(Index));
    }

    private string? FirstModelError() =>
        ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage)
            .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));

    private void SetPageChrome(UserShell shell)
    {
        ViewData["Shell"] = shell;
        ViewData["Active"] = "Subjects";
        ViewData["Title"] = User.IsInRole(Roles.Admin) ? "Courses" : "My Courses";
    }
}
