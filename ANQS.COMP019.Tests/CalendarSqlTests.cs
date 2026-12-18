using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Enums;
using ANQS.COMP019.Web.Services;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace ANQS.COMP019.Tests;

public class CalendarSqlTests
{
    [Test, Explicit("Requires the Dec 18 synthetic fixtures and current migrations on localhost")]
    public async Task StudentVisibilityAndCompletion()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=localhost;Database=KokuCalendarCrudTestDb;Trusted_Connection=True;TrustServerCertificate=True;")
            .Options;
        await using var db = new ApplicationDbContext(options);
        Assert.That(await db.Database.GetPendingMigrationsAsync(), Is.Empty,
            "Review test database migrations before running this test.");
        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            Task<string> UserId(string studentId) => db.Users
                .Where(u => u.StudentID == studentId).Select(u => u.Id).SingleAsync();
            var regular = await UserId("2026-99003-MN-0");
            var irregular = await UserId("2026-99004-MN-0");
            var pending = await UserId("2026-99005-MN-0");
            var admin = await UserId("2026-99001-MN-0");
            var calendar = new CalendarService(db, TimeProvider.System);
            var tasks = new ToDoService(db, TimeProvider.System);
            var entry = await calendar.GetVisibleEntryAsync(2, regular);
            Assert.That(entry?.CourseCode, Is.EqualTo("COMP 019"));
            Assert.That(await calendar.GetVisibleEntryAsync(1, irregular), Is.Not.Null);
            Assert.That(await calendar.GetVisibleEntryAsync(2, irregular), Is.Null);
            Assert.That(await calendar.GetVisibleEntryAsync(2, pending), Is.Null);
            var task = (await tasks.GetMyTasksAsync(regular)).Single(t => t.CalendarID == 2);
            var id = task.ToDoID;
            Assert.That(await tasks.ReopenAsync(id, regular), Is.True);
            Assert.That(await tasks.CompleteAsync(id, admin), Is.False);
            Assert.That(await tasks.GetMyTaskAsync(id, admin), Is.Null);
            Assert.That((await tasks.GetMyTaskAsync(id, regular))!.Status, Is.Not.EqualTo(ToDoStatus.Completed));
            var before = ToDoSummaryResponse.FromTasks(await tasks.GetMyTasksAsync(regular));
            Assert.That(await tasks.CompleteAsync(id, regular), Is.True);
            Assert.That(await tasks.CompleteAsync(id, regular), Is.True);
            Assert.That(await tasks.ReopenAsync(id, admin), Is.False);
            var after = ToDoSummaryResponse.FromTasks(await tasks.GetMyTasksAsync(regular));
            Assert.That(after.Completed, Is.EqualTo(before.Completed + 1));
            Assert.That(await tasks.ReopenAsync(id, regular), Is.True);
            Assert.That(ToDoSummaryResponse.FromTasks(await tasks.GetMyTasksAsync(regular)), Is.EqualTo(before));
            Assert.That(await calendar.ArchiveAsync(2, admin), Is.True);
            Assert.That(await calendar.GetVisibleEntryAsync(2, regular), Is.Null);
            Assert.That(await tasks.GetMyTaskAsync(id, regular), Is.Null);
        }
        finally
        {
            await transaction.RollbackAsync();
        }
    }
}
