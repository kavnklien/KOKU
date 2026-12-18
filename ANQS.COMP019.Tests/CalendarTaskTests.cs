using ANQS.COMP019.Web.Controllers;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
using ANQS.COMP019.Web.Models.Enums;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NUnit.Framework;
using System.Reflection;

namespace ANQS.COMP019.Tests;

public class CalendarTaskTests
{
    [TestCase(ToDoStatus.Pending, -1, ToDoStatus.Pending)]
    [TestCase(ToDoStatus.Pending, 0, ToDoStatus.Missing)]
    [TestCase(ToDoStatus.Pending, 1, ToDoStatus.Missing)]
    [TestCase(ToDoStatus.Missing, -1, ToDoStatus.Pending)]
    [TestCase(ToDoStatus.Completed, 1, ToDoStatus.Completed)]
    public void EffectiveStatus(ToDoStatus stored, int ticks, ToDoStatus expected)
    {
        var due = DateTime.UnixEpoch;
        Assert.That(ToDoStatusRules.GetEffectiveStatus(stored, due, due.AddTicks(ticks)), Is.EqualTo(expected));
    }

    [Test]
    public void NoDeadlinePreservesStatus()
    {
        foreach (var status in Enum.GetValues<ToDoStatus>())
            Assert.That(ToDoStatusRules.GetEffectiveStatus(status, null, DateTime.UnixEpoch), Is.EqualTo(status));
    }

    [TestCase("Create")]
    [TestCase("Update")]
    [TestCase("Archive")]
    [TestCase("AssignTasks")]
    public void ManagementRequiresPostAndRoles(string action)
    {
        var method = typeof(CalendarApiController).GetMethod(action)!;
        Assert.That(method.GetCustomAttribute<HttpPostAttribute>(), Is.Not.Null);
        Assert.That(method.GetCustomAttribute<AuthorizeAttribute>()?.Roles, Is.EqualTo("Admin,Officer"));
    }

    [Test]
    public void MissingIsSeparateFromPending()
    {
        var tasks = Enum.GetValues<ToDoStatus>().Select(s => new ToDo { Status = s }).ToList();
        var summary = ToDoSummaryResponse.FromTasks(tasks);
        var dashboard = new DashboardViewModel { Deadlines = tasks.Select(t => new DeadlineItem
        {
            IsDone = t.Status == ToDoStatus.Completed,
            IsMissing = t.Status == ToDoStatus.Missing
        }).ToList() };
        Assert.That(summary, Is.EqualTo(new ToDoSummaryResponse(3, 1, 1, 1)));
        Assert.That(dashboard.PendingTaskCount, Is.EqualTo(summary.Pending));
        Assert.That(dashboard.CompletedTaskCount, Is.EqualTo(summary.Completed));
    }
}
