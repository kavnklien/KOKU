using System.Reflection;
using System.Security.Claims;
using ANQS.COMP019.Web.Controllers;
using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using NUnit.Framework;

namespace ANQS.COMP019.Tests;

[TestFixture]
public class SettingsAndEnrollmentGuardTests
{
    private sealed class TempDataStub : Dictionary<string, object?>, ITempDataDictionary
    {
        public void Keep() { }
        public void Keep(string key) { }
        public void Load() { }
        public object? Peek(string key) => TryGetValue(key, out var val) ? val : null;
        public void Save() { }
    }

    private sealed class SettingsStub(
        UserShell shell,
        SettingsOperationResult? snResult = null,
        SettingsOperationResult? enrollResult = null)
        : ISettingsService, IUserShellService
    {
        public Task<UserShell> BuildShellAsync(ClaimsPrincipal principal, UserRole? roleOverride = null) =>
            Task.FromResult(shell);

        public Task<SettingsPageViewModel?> GetSettingsAsync(string userId, bool isAdmin) =>
            Task.FromResult<SettingsPageViewModel?>(new SettingsPageViewModel
            {
                FullName = shell.FullName,
                StudentID = shell.StudentNumber,
                RoleLabel = shell.RoleLabel,
                AccountStatus = "ACTIVE",
                IsAdmin = isAdmin,
                TotalCoursesCount = 2,
                EnrolledCount = 2,
                AvailableSubjects =
                [
                    new SubjectOptionItem { CourseCode = "COMP 019", CourseTitle = "Application Development", IsEnrolled = true },
                    new SubjectOptionItem { CourseCode = "MATH 018", CourseTitle = "Linear Algebra", IsEnrolled = true }
                ],
                EnrollmentForm = new UpdateEnrollmentsViewModel
                {
                    EnrollmentStatus = RegisterViewModel.Regular,
                    SelectedSubjects = ["COMP 019", "MATH 018"]
                }
            });

        public Task<SettingsOperationResult> RequestStudentNumberChangeAsync(
            string userId,
            RequestStudentNumberChangeViewModel model) =>
            Task.FromResult(snResult ?? new SettingsOperationResult(true, AppliedImmediately: shell.IsAdmin));

        public Task<SettingsOperationResult> CancelStudentNumberChangeAsync(string userId) =>
            Task.FromResult(new SettingsOperationResult(true));

        public Task<SettingsOperationResult> UpdateEnrollmentsAsync(
            string userId,
            UpdateEnrollmentsViewModel model) =>
            Task.FromResult(enrollResult ?? new SettingsOperationResult(true, AppliedImmediately: shell.IsAdmin));

        public Task<SettingsOperationResult> CancelEnrollmentChangeAsync(string userId) =>
            Task.FromResult(new SettingsOperationResult(true));
    }

    private static SettingsController CreateController(
        UserShell shell,
        SettingsOperationResult? snResult = null,
        SettingsOperationResult? enrollResult = null)
    {
        var stub = new SettingsStub(shell, snResult, enrollResult);
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "user-46")], "Test"))
        };
        return new SettingsController(stub, stub)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataStub()
        };
    }

    [Test]
    public void ValidateSelection_RegularWithAllCoursesSelected_Succeeds()
    {
        // Arrange
        IReadOnlyList<string> catalog = ["COMP 019", "MATH 018", "GEED 008"];

        // Act
        var result = EnrollmentChangeRequestStore.ValidateSelection(
            RegisterViewModel.Regular,
            ["COMP 019", "MATH 018", "GEED 008"],
            catalog,
            isAdmin: false);

        // Assert
        Assert.That(result.IsValid, Is.True);
        Assert.That(result.IsIrregular, Is.False);
        Assert.That(result.TargetCodes, Has.Count.EqualTo(3));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ValidateSelection_RegularWithUncheckedSubject_BlocksSaveWithClearMessage(bool isAdmin)
    {
        // Arrange
        IReadOnlyList<string> catalog = ["COMP 019", "MATH 018", "GEED 008"];

        // Act: user kept Regular standing but unchecked GEED 008
        var result = EnrollmentChangeRequestStore.ValidateSelection(
            RegisterViewModel.Regular,
            ["COMP 019", "MATH 018"],
            catalog,
            isAdmin);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.ErrorField, Is.EqualTo(nameof(UpdateEnrollmentsViewModel.SelectedSubjects)));
        Assert.That(result.ErrorMessage, Does.Contain("Irregular"));
        if (!isAdmin)
        {
            Assert.That(result.ErrorMessage, Does.Contain("Class President approval"));
        }
    }

    [Test]
    public void ValidateSelection_RegularWithEmptySelectionWhenCoursesExist_BlocksSave()
    {
        // Arrange
        IReadOnlyList<string> catalog = ["COMP 019", "MATH 018"];

        // Act
        var result = EnrollmentChangeRequestStore.ValidateSelection(
            RegisterViewModel.Regular,
            Array.Empty<string>(),
            catalog,
            isAdmin: false);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.ErrorField, Is.EqualTo(nameof(UpdateEnrollmentsViewModel.SelectedSubjects)));
    }

    [Test]
    public void ValidateSelection_IrregularWithSubset_SucceedsAndEmptySelectionFails()
    {
        // Arrange
        IReadOnlyList<string> catalog = ["COMP 019", "MATH 018"];

        // Act
        var subsetResult = EnrollmentChangeRequestStore.ValidateSelection(
            RegisterViewModel.Irregular,
            ["COMP 019"],
            catalog,
            isAdmin: false);
        var emptyResult = EnrollmentChangeRequestStore.ValidateSelection(
            RegisterViewModel.Irregular,
            Array.Empty<string>(),
            catalog,
            isAdmin: false);

        // Assert
        Assert.That(subsetResult.IsValid, Is.True);
        Assert.That(subsetResult.IsIrregular, Is.True);
        Assert.That(subsetResult.ReconciledToRegular, Is.False);
        Assert.That(subsetResult.TargetCodes, Is.EquivalentTo(new[] { "COMP 019" }));
        Assert.That(emptyResult.IsValid, Is.False);
        Assert.That(emptyResult.ErrorMessage, Does.Contain("at least one"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ValidateSelection_IrregularWithAllActiveCoursesSelected_ReconcilesToRegular(bool isAdmin)
    {
        // Arrange
        IReadOnlyList<string> catalog = ["COMP 019", "MATH 018", "GEED 008"];

        // Act: user kept Irregular standing selected but checked every active course
        var result = EnrollmentChangeRequestStore.ValidateSelection(
            RegisterViewModel.Irregular,
            ["COMP 019", "MATH 018", "GEED 008"],
            catalog,
            isAdmin);

        // Assert
        Assert.That(result.IsValid, Is.True);
        Assert.That(result.IsIrregular, Is.False);
        Assert.That(result.ReconciledToRegular, Is.True);
        Assert.That(result.TargetCodes, Is.EquivalentTo(catalog));
    }

    [Test]
    public async Task SettingsController_IrregularAllCoursesReconciled_ShowsClearReconciliationNotice()
    {
        // Arrange: Admin direct reconciliation + Student approval-queued reconciliation
        var adminController = CreateController(
            UserShell.ForRole(UserRole.Admin),
            enrollResult: new SettingsOperationResult(true, AppliedImmediately: true, ReconciledToRegular: true));
        var studentController = CreateController(
            UserShell.ForRole(UserRole.Student),
            enrollResult: new SettingsOperationResult(true, AppliedImmediately: false, ReconciledToRegular: true));

        var form = new UpdateEnrollmentsViewModel
        {
            EnrollmentStatus = RegisterViewModel.Irregular,
            SelectedSubjects = ["COMP 019", "MATH 018"]
        };

        // Act
        var adminResult = await adminController.UpdateEnrollments(form);
        var studentResult = await studentController.UpdateEnrollments(form);

        // Assert
        Assert.That(adminResult, Is.TypeOf<RedirectToActionResult>());
        Assert.That(adminController.TempData["SettingsSuccess"]?.ToString(), Does.Contain("Regular (All Courses)"));
        Assert.That(adminController.TempData["SettingsSuccess"]?.ToString(), Does.Not.Contain("approval"));

        Assert.That(studentResult, Is.TypeOf<RedirectToActionResult>());
        Assert.That(studentController.TempData["SettingsSuccess"]?.ToString(), Does.Contain("Regular (All Courses)"));
        Assert.That(studentController.TempData["SettingsSuccess"]?.ToString(), Does.Contain("Class President approval"));
    }

    [Test]
    public void HasActualChange_DetectsStandingOrCourseDifferencesAccurately()
    {
        // Arrange & Act
        var unchanged = EnrollmentChangeRequestStore.HasActualChange(
            "Regular", ["COMP 019", "MATH 018"],
            "Regular", ["math 018", "comp 019"]);
        var standingChanged = EnrollmentChangeRequestStore.HasActualChange(
            "Regular", ["COMP 019", "MATH 018"],
            "Irregular", ["COMP 019", "MATH 018"]);
        var coursesChanged = EnrollmentChangeRequestStore.HasActualChange(
            "Irregular", ["COMP 019", "MATH 018"],
            "Irregular", ["COMP 019"]);

        // Assert
        Assert.That(unchanged, Is.False);
        Assert.That(standingChanged, Is.True);
        Assert.That(coursesChanged, Is.True);
    }

    [Test]
    public void EnrollmentPayload_RoundTripsCleanlyAndHandlesInvalidJson()
    {
        // Arrange
        var ts = new DateTimeOffset(2026, 12, 21, 14, 0, 0, TimeSpan.Zero);
        var payload = new EnrollmentChangeRequestStore.PendingEnrollmentPayload(
            Standing: RegisterViewModel.Irregular,
            Courses: ["MATH 018", "COMP 019", "comp 019"],
            RequestedAt: ts);

        // Act
        var json = EnrollmentChangeRequestStore.Serialize(payload);
        var ok = EnrollmentChangeRequestStore.TryDeserialize(json, out var decoded);
        var bad = EnrollmentChangeRequestStore.TryDeserialize("{not-json", out var invalid);

        // Assert
        Assert.That(ok, Is.True);
        Assert.That(decoded, Is.Not.Null);
        Assert.That(decoded!.Standing, Is.EqualTo(RegisterViewModel.Irregular));
        Assert.That(decoded.Courses, Is.EqualTo(new[] { "COMP 019", "MATH 018" }));
        Assert.That(decoded.RequestedAt, Is.EqualTo(ts));
        Assert.That(bad, Is.False);
        Assert.That(invalid, Is.Null);
    }

    [Test]
    public async Task SettingsController_AdminStudentNumberUpdateAppliesDirectlyWithoutApprovalMessage()
    {
        // Arrange
        var controller = CreateController(
            UserShell.ForRole(UserRole.Admin),
            snResult: new SettingsOperationResult(true, AppliedImmediately: true));

        // Act
        var result = await controller.RequestStudentNumberChange(new RequestStudentNumberChangeViewModel
        {
            RequestedStudentNumber = "2026-00099-MN-0"
        });

        // Assert
        Assert.That(result, Is.TypeOf<RedirectToActionResult>());
        var message = controller.TempData["SettingsSuccess"]?.ToString();
        Assert.That(message, Does.Contain("Student Number updated"));
        Assert.That(message, Does.Not.Contain("approval"));
    }

    [Test]
    public async Task SettingsController_NonAdminCourseChangeSubmitsForApprovalAndRegularGuardReopensEditor()
    {
        // Arrange: non-admin valid change request
        var studentController = CreateController(
            UserShell.ForRole(UserRole.Student),
            enrollResult: new SettingsOperationResult(true, AppliedImmediately: false));

        // Act 1: valid course change request
        var okResult = await studentController.UpdateEnrollments(new UpdateEnrollmentsViewModel
        {
            EnrollmentStatus = RegisterViewModel.Irregular,
            SelectedSubjects = ["COMP 019"]
        });

        // Arrange: Regular save guard rejection
        var guardController = CreateController(
            UserShell.ForRole(UserRole.Student),
            enrollResult: new SettingsOperationResult(
                false,
                ErrorField: nameof(UpdateEnrollmentsViewModel.SelectedSubjects),
                ErrorMessage: "Regular (All Courses) standing includes all active courses."));

        // Act 2: blocked Regular save
        var blockedResult = await guardController.UpdateEnrollments(new UpdateEnrollmentsViewModel
        {
            EnrollmentStatus = RegisterViewModel.Regular,
            SelectedSubjects = ["COMP 019"]
        });

        // Assert
        Assert.That(okResult, Is.TypeOf<RedirectToActionResult>());
        Assert.That(studentController.TempData["SettingsSuccess"]?.ToString(), Does.Contain("Class President approval"));

        Assert.That(blockedResult, Is.TypeOf<ViewResult>());
        var viewModel = (SettingsPageViewModel)((ViewResult)blockedResult).Model!;
        Assert.That(viewModel.OpenEnrollmentEditor, Is.True);
        Assert.That(guardController.ModelState.IsValid, Is.False);
    }

    [Test]
    public void EnrollmentApprovalEndpoints_KeepAdminRoleAndAntiforgeryGuards()
    {
        // Arrange
        var adminAuthorize = typeof(AdminController).GetCustomAttribute<AuthorizeAttribute>();
        var approveMethod = typeof(AdminController).GetMethod(nameof(AdminController.ApproveEnrollmentChange))!;
        var rejectMethod = typeof(AdminController).GetMethod(nameof(AdminController.RejectEnrollmentChange))!;
        var cancelMethod = typeof(SettingsController).GetMethod(nameof(SettingsController.CancelEnrollmentChange))!;

        // Assert
        Assert.That(adminAuthorize?.Policy, Is.EqualTo("ActiveUser"));
        Assert.That(adminAuthorize?.Roles, Is.EqualTo(Roles.Admin));
        Assert.That(approveMethod.GetCustomAttribute<HttpPostAttribute>(), Is.Not.Null);
        Assert.That(approveMethod.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>(), Is.Not.Null);
        Assert.That(rejectMethod.GetCustomAttribute<HttpPostAttribute>(), Is.Not.Null);
        Assert.That(rejectMethod.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>(), Is.Not.Null);
        Assert.That(cancelMethod.GetCustomAttribute<HttpPostAttribute>(), Is.Not.Null);
        Assert.That(cancelMethod.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>(), Is.Not.Null);
    }
}
