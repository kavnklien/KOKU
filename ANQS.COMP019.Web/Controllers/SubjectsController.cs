using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ANQS.COMP019.Web.Controllers;

[Authorize(Policy = "ActiveUser", Roles = Roles.Admin)]
public sealed class SubjectsController(
    ISubjectService subjectService,
    IUserShellService userShellService) : Controller
{
    // GET: /Subjects
    [HttpGet("/Subjects")]
    [HttpGet("/Subjects/Index")]
    public async Task<IActionResult> Index()
    {
        var shell = await userShellService.BuildShellAsync(User);
        var catalog = await subjectService.GetCatalogAsync();
        SetPageChrome(shell);
        return View(catalog);
    }

    // POST: /Subjects/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind(Prefix = "NewSubject")] CreateSubjectViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return await RebuildIndexWithErrorsAsync(model);
        }

        var result = await subjectService.CreateAsync(model);
        if (!result.Succeeded)
        {
            var key = string.IsNullOrEmpty(result.ErrorField)
                ? string.Empty
                : $"NewSubject.{result.ErrorField}";
            ModelState.AddModelError(key, result.ErrorMessage ?? "Could not add course.");
            return await RebuildIndexWithErrorsAsync(model);
        }

        TempData["SubjectSuccess"] = $"Course '{model.CourseCode}' was added to the catalog.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Subjects/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditSubjectViewModel model)
    {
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

        TempData["SubjectSuccess"] = $"Updated '{model.CourseCode}' title.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Subjects/Delete
    [HttpPost]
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

    private async Task<IActionResult> RebuildIndexWithErrorsAsync(CreateSubjectViewModel newSubject)
    {
        var shell = await userShellService.BuildShellAsync(User);
        var catalog = await subjectService.GetCatalogAsync();
        var rebuilt = new SubjectCatalogViewModel
        {
            Subjects = catalog.Subjects,
            NewSubject = newSubject,
            RegularStudentCount = catalog.RegularStudentCount
        };

        SetPageChrome(shell);
        return View(nameof(Index), rebuilt);
    }

    private void SetPageChrome(UserShell shell)
    {
        ViewData["Shell"] = shell;
        ViewData["Active"] = "Subjects";
        ViewData["Title"] = "Course Catalog";
    }
}
