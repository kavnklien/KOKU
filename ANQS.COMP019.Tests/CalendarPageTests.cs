using System.Security.Claims;
using ANQS.COMP019.Web.Controllers;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
using ANQS.COMP019.Web.Models.Enums;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NUnit.Framework;

namespace ANQS.COMP019.Tests;

public class CalendarPageTests
{
    private sealed class Fixture(params ToDo[] rows) : IToDoService, IUserShellService
    {
        public Task<UserShell> BuildShellAsync(ClaimsPrincipal principal, UserRole? roleOverride = null) =>
            Task.FromResult(UserShell.ForRole(roleOverride ?? UserRole.Student));

        public Task<IReadOnlyList<ToDo>> GetMyTasksAsync(string userId)
        {
            Assert.That(userId, Is.EqualTo("student"));
            return Task.FromResult<IReadOnlyList<ToDo>>(rows);
        }

        public Task<ToDo?> GetMyTaskAsync(int id, string userId) => throw new NotSupportedException();
        public Task<ToDo> CreatePersonalAsync(PersonalTaskInputModel model, string userId) => throw new NotSupportedException();
        public Task<ToDo?> UpdatePersonalAsync(int toDoId, PersonalTaskInputModel model, string userId) => throw new NotSupportedException();
        public Task<bool> DeletePersonalAsync(int toDoId, string userId) => throw new NotSupportedException();
        public Task<bool> ReopenAsync(int id, string userId) => throw new NotSupportedException();
        public Task<bool> CompleteAsync(int id, string userId) => throw new NotSupportedException();
        public Task<int> AssignCalendarTasksAsync(int id, string userId) => throw new NotSupportedException();
    }

    private static CalendarController Controller(params ToDo[] rows)
    {
        var fixture = new Fixture(rows);
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "student")], "Test"))
        };
        return new CalendarController(fixture, fixture, TimeProvider.System)
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };
    }

    [Test]
    public async Task CalendarRequiresAnActiveAccountAndUserId()
    {
        var policies = typeof(CalendarController).GetCustomAttributes(typeof(AuthorizeAttribute), true);
        Assert.That(policies.Cast<AuthorizeAttribute>().Select(p => p.Policy), Does.Contain("ActiveUser"));
        var controller = Controller();
        controller.HttpContext.User = new ClaimsPrincipal();
        Assert.That(await controller.Index(), Is.TypeOf<ChallengeResult>());
    }

    [Test]
    public async Task EmptyAccountDoesNotGetSampleTasks()
    {
        var view = (ViewResult)await Controller().Create();
        var model = (CalendarViewModel)view.Model!;
        Assert.That(model.OpenCreateOnLoad, Is.True);
        Assert.That(model.Tasks, Is.Empty);
    }

    [Test]
    public async Task CalendarUsesPersonalProgressIdAndPreservesUtcAndUndatedTasks()
    {
        var due = new DateTime(2026, 12, 23, 15, 59, 0, DateTimeKind.Unspecified);
        var controller = Controller(
            new ToDo { ToDoID = 3, CalendarID = 2, Status = ToDoStatus.Completed,
                Calendar = new Calendar { CalendarID = 2, Title = "Project", CourseCode = "COMP 019", Deadline = due } },
            new ToDo { ToDoID = 4, CustomTitle = "Read" });
        var view = (ViewResult)await controller.Index();
        var tasks = ((CalendarViewModel)view.Model!).Tasks;
        Assert.That(tasks.Select(t => t.Id), Is.EqualTo(new[] { 3, 4 }));
        Assert.That(tasks[0].IsCompleted, Is.True);
        Assert.That(tasks[0].Title, Is.EqualTo("Project"));
        Assert.That(tasks[0].CourseCode, Is.EqualTo("COMP 019"));
        Assert.That(tasks[0].DueAt, Is.EqualTo(new DateTimeOffset(due, TimeSpan.Zero)));
        Assert.That(tasks[1].Scope, Is.EqualTo("Personal"));
        Assert.That(tasks[1].DueAt, Is.Null);
        Assert.That(tasks[1].IsCompleted, Is.False);
    }
}
