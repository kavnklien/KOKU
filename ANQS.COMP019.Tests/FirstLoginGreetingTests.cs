using System.Reflection;
using System.Security.Claims;
using ANQS.COMP019.Web.Controllers;
using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace ANQS.COMP019.Tests;

[TestFixture]
public class FirstLoginGreetingTests
{
    private sealed class GreetingDashboardFixture(UserShell shell)
        : IUserShellService, IToDoService, IAnnouncementService
    {
        public Task<UserShell> BuildShellAsync(ClaimsPrincipal principal, UserRole? roleOverride = null) =>
            Task.FromResult(shell);

        public Task<IReadOnlyList<ToDo>> GetMyTasksAsync(string userId) =>
            Task.FromResult<IReadOnlyList<ToDo>>(Array.Empty<ToDo>());

        public Task<ToDo?> GetMyTaskAsync(int toDoId, string userId) => throw new NotSupportedException();
        public Task<ToDo> CreatePersonalAsync(PersonalTaskInputModel model, string userId) => throw new NotSupportedException();
        public Task<ToDo?> UpdatePersonalAsync(int toDoId, PersonalTaskInputModel model, string userId) => throw new NotSupportedException();
        public Task<bool> DeletePersonalAsync(int toDoId, string userId) => throw new NotSupportedException();
        public Task<bool> CompleteAsync(int toDoId, string userId) => throw new NotSupportedException();
        public Task<bool> ReopenAsync(int toDoId, string userId) => throw new NotSupportedException();
        public Task<int> AssignCalendarTasksAsync(int calendarId, string userId) => throw new NotSupportedException();

        public Task<DashboardAnnouncementsData> GetDashboardDataAsync(string userId, UserRole effectiveRole) =>
            Task.FromResult(new DashboardAnnouncementsData(
                ActiveAnnouncements: Array.Empty<AnnouncementBoardItem>(),
                SubjectFilters: ["General"],
                ModalSubjects: ["General"],
                EnrollmentStatus: "Regular",
                EnrolledSubjects: Array.Empty<string>(),
                TotalSubjectCount: 0));

        public Task<AnnouncementsViewModel> GetBoardAsync(string userId, UserRole effectiveRole, string currentUserName) => throw new NotSupportedException();
        public Task<AnnouncementActionResult> CreateAsync(string actingUserId, AnnouncementInputModel input) => throw new NotSupportedException();
        public Task<AnnouncementActionResult> EditAsync(string actingUserId, AnnouncementInputModel input) => throw new NotSupportedException();
        public Task<AnnouncementActionResult> TogglePinAsync(string actingUserId, int announcementId) => throw new NotSupportedException();
        public Task<AnnouncementActionResult> DeleteAsync(string actingUserId, int announcementId) => throw new NotSupportedException();
    }

    [Test]
    public void RecordSuccessfulLogin_FirstLoginSetsFirstLoginSession_AndSecondLoginTransitionsToReturning()
    {
        // Arrange: brand-new approved student who has never signed in yet.
        var user = new ApplicationUser
        {
            FirstName = "Maria",
            LastName = "Santos",
            StudentID = "0000-00011-MN-0",
            IsApproved = true,
            AccountStatus = "ACTIVE"
        };
        var firstLoginUtc = new DateTimeOffset(2027, 1, 2, 1, 0, 0, TimeSpan.Zero);
        var secondLoginUtc = firstLoginUtc.AddHours(6);

        // Act & Assert: before first sign-in
        Assert.That(user.LoginCount, Is.Zero);
        Assert.That(user.LastLoginAt, Is.Null);
        Assert.That(AccountService.IsFirstLoginSession(user), Is.False);

        // Act & Assert: first successful login
        AccountService.RecordSuccessfulLogin(user, firstLoginUtc);
        Assert.That(user.LoginCount, Is.EqualTo(1));
        Assert.That(user.LastLoginAt, Is.EqualTo(firstLoginUtc));
        Assert.That(AccountService.IsFirstLoginSession(user), Is.True);

        // Act & Assert: second successful login
        AccountService.RecordSuccessfulLogin(user, secondLoginUtc);
        Assert.That(user.LoginCount, Is.EqualTo(2));
        Assert.That(user.LastLoginAt, Is.EqualTo(secondLoginUtc));
        Assert.That(AccountService.IsFirstLoginSession(user), Is.False);
    }

    [Test]
    public void IsFirstLoginSession_ExistingPreMigrationActiveAccount_StaysReturningBeforeAndAfterNextLogin()
    {
        // Arrange: simulates an existing ACTIVE approved user after migration backfill (LoginCount = 1, LastLoginAt = null).
        var existingUser = new ApplicationUser
        {
            FirstName = "Kavin",
            LastName = "Quinto",
            StudentID = "0000-00001-MN-0",
            IsApproved = true,
            AccountStatus = "ACTIVE",
            LoginCount = 1,
            LastLoginAt = null
        };

        // Assert: existing active session stays "Welcome back"
        Assert.That(AccountService.IsFirstLoginSession(existingUser), Is.False);

        // Act: next login after migration increments LoginCount to 2
        AccountService.RecordSuccessfulLogin(existingUser, new DateTimeOffset(2027, 1, 2, 2, 0, 0, TimeSpan.Zero));

        // Assert: still returning user
        Assert.That(existingUser.LoginCount, Is.EqualTo(2));
        Assert.That(AccountService.IsFirstLoginSession(existingUser), Is.False);
    }

    [TestCase(true, "Maria", "Welcome, Maria!")]
    [TestCase(false, "Maria", "Welcome back, Maria!")]
    public void UserShell_WelcomeGreeting_FormatsFirstTimeAndReturningGreetings(
        bool isFirstLogin,
        string firstName,
        string expectedGreeting)
    {
        // Arrange
        var shell = new UserShell
        {
            FirstName = firstName,
            FullName = $"{firstName} Santos",
            Role = UserRole.Student,
            IsFirstLogin = isFirstLogin
        };

        // Act & Assert
        Assert.That(shell.WelcomeGreeting, Is.EqualTo(expectedGreeting));
    }

    [TestCase(true, "Welcome, Patricia!")]
    [TestCase(false, "Welcome back, Patricia!")]
    public async Task HomeController_Index_ExposesExpectedGreetingOnDashboardShell(
        bool isFirstLogin,
        string expectedGreeting)
    {
        // Arrange
        var shell = new UserShell
        {
            FirstName = "Patricia",
            FullName = "Patricia Lim",
            StudentNumber = "0000-00002-MN-0",
            Role = UserRole.Student,
            IsFirstLogin = isFirstLogin
        };
        var fixture = new GreetingDashboardFixture(shell);
        var controller = new HomeController(fixture, fixture, fixture);
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "student-1"),
            new Claim("AccountStatus", "ACTIVE"),
            new Claim("IsApproved", bool.TrueString)
        ], "TestAuth"));
        var httpContext = new DefaultHttpContext { User = principal };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        var routeData = new RouteData();
        routeData.Values["controller"] = "Home";
        routeData.Values["action"] = "Index";
        var actionContext = new ActionContext(httpContext, routeData, new ActionDescriptor());
        var executingContext = new ActionExecutingContext(
            actionContext,
            new List<IFilterMetadata>(),
            new Dictionary<string, object?>(),
            controller);

        IActionResult? actionResult = null;

        // Act: run controller filter (populates _shell) and Index()
        await controller.OnActionExecutionAsync(executingContext, async () =>
        {
            actionResult = await controller.Index();
            return new ActionExecutedContext(actionContext, new List<IFilterMetadata>(), controller)
            {
                Result = actionResult
            };
        });

        // Assert
        var authAttr = typeof(HomeController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.That(authAttr?.Policy, Is.EqualTo("ActiveUser"));
        Assert.That(actionResult, Is.InstanceOf<ViewResult>());
        var model = ((ViewResult)actionResult!).Model as DashboardViewModel;
        Assert.That(model, Is.Not.Null);
        Assert.That(model!.Shell.IsFirstLogin, Is.EqualTo(isFirstLogin));
        Assert.That(model.Shell.WelcomeGreeting, Is.EqualTo(expectedGreeting));
    }

    [Test]
    public void ApplicationDbContext_HasNoPendingModelChangesAfterAddUserLoginTrackingMigration()
    {
        // Arrange: mirror Program.cs Identity + DbContext configuration (MaxLengthForKeys = 128).
        var services = new ServiceCollection();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=KokuModelCheck;Trusted_Connection=True;"));
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.Stores.MaxLengthForKeys = 128;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var migrationsAssembly = db.GetService<IMigrationsAssembly>();
        var modelDiffer = db.GetService<IMigrationsModelDiffer>();
        var modelInitializer = db.GetService<IModelRuntimeInitializer>();
        var designTimeModel = db.GetService<IDesignTimeModel>().Model;

        Assert.That(migrationsAssembly.ModelSnapshot, Is.Not.Null);
        var snapshotModel = modelInitializer.Initialize(migrationsAssembly.ModelSnapshot!.Model);

        // Act
        var differences = modelDiffer.GetDifferences(
            snapshotModel.GetRelationalModel(),
            designTimeModel.GetRelationalModel());

        // Assert
        Assert.That(differences, Is.Empty,
            "EF Core ModelSnapshot must match ApplicationDbContext with zero pending model changes. Diffs: " +
            string.Join(", ", differences.Select(d => d.GetType().Name)));
    }
}
