using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models.Entities;
using ANQS.COMP019.Web.Models.Enums;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using NUnit.Framework;
using System.Text.RegularExpressions;

namespace ANQS.COMP019.Tests;

public class CalendarAssignmentSqlTests
{
    // A separate SQL session per request, with only synthetic rows in tempdb.
    // The unpooled owner connection keeps the shared temporary tables alive.
    private const string Connection =
        "Server=localhost;Database=tempdb;Trusted_Connection=True;" +
        "TrustServerCertificate=True;Pooling=False;Connect Timeout=6";

    private sealed class TemporaryModel(ModelCustomizerDependencies dependencies)
        : ModelCustomizer(dependencies)
    {
        internal static readonly string Prefix = "##KokuTest_" + Guid.NewGuid().ToString("N") + "_";

        public override void Customize(ModelBuilder builder, DbContext db)
        {
            base.Customize(builder, db);
            foreach (var entity in builder.Model.GetEntityTypes().ToArray())
                entity.SetTableName(Prefix + entity.GetTableName());
        }
    }

    private static ApplicationDbContext OpenContext(Overlap? overlap = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(Connection)
            .ReplaceService<IModelCustomizer, TemporaryModel>();
        if (overlap != null) options.AddInterceptors(overlap);
        var db = new ApplicationDbContext(options.Options);
        Assert.That(db.Model.GetEntityTypes().All(t => t.GetSchema() == null &&
            t.GetTableName()!.StartsWith(TemporaryModel.Prefix, StringComparison.Ordinal)), Is.True);
        return db;
    }

    // Give a competing request time to read the same empty set on an unguarded
    // implementation. A protected second request waits until the first commits.
    private sealed class Overlap : SaveChangesInterceptor
    {
        private readonly TaskCompletionSource both = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int writers;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref writers) == 2) both.TrySetResult();
            await Task.WhenAny(both.Task, Task.Delay(1500, cancellationToken));
            return result;
        }
    }

    [Test, Explicit("Requires local SQL Server with Windows authentication and tempdb access")]
    public async Task ConcurrentAssignmentCreatesExactlyOneTaskPerEligibleUser()
    {
        await using var owner = OpenContext();
        await owner.Database.OpenConnectionAsync();
        var script = owner.Database.GenerateCreateScript();
        foreach (var batch in Regex.Split(script, @"(?im)^\s*GO\s*$"))
        {
            if (string.IsNullOrWhiteSpace(batch)) continue;
            Assert.That(batch, Does.Contain("[" + TemporaryModel.Prefix));
            await using var command = owner.Database.GetDbConnection().CreateCommand();
            command.CommandText = batch;
            await command.ExecuteNonQueryAsync();
        }

        const string course = "QA101";
        owner.Subjects.Add(new Subject { CourseCode = course, CourseTitle = "Test course" });
        foreach (var role in Roles.All)
            owner.Roles.Add(new IdentityRole(role) { Id = role, NormalizedName = role.ToUpperInvariant() });

        string[] eligible = ["admin", "officer", "student"];
        foreach (var id in eligible.Concat(["unenrolled", "unapproved"]))
        {
            owner.Users.Add(new ApplicationUser
            {
                Id = id, StudentID = id, FirstName = "Test", LastName = id,
                UserName = id, AccountStatus = "ACTIVE", IsApproved = id != "unapproved"
            });
            var role = id switch
            {
                "admin" => Roles.Admin, "officer" => Roles.Officer, _ => Roles.Student
            };
            owner.UserRoles.Add(new IdentityUserRole<string> { UserId = id, RoleId = role });
            if (id != "unenrolled")
                owner.StudentSubjects.Add(new StudentSubject { UserId = id, CourseCode = course });
        }
        var entry = new Calendar
        {
            UserId = "admin", CourseCode = course, Title = "Concurrency check",
            Deadline = DateTime.UtcNow.AddDays(2)
        };
        owner.Calendars.Add(entry);
        await owner.SaveChangesAsync();

        var overlap = new Overlap();
        await using var left = OpenContext(overlap);
        await using var right = OpenContext(overlap);
        await Task.WhenAll(left.Database.OpenConnectionAsync(), right.Database.OpenConnectionAsync());
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<int> Assign(ApplicationDbContext db, string actor)
        {
            await start.Task;
            return await new ToDoService(db, TimeProvider.System)
                .AssignCalendarTasksAsync(entry.CalendarID, actor);
        }
        var first = Assign(left, "admin");
        var second = Assign(right, "officer");
        start.SetResult();
        var counts = await Task.WhenAll(first, second);
        Assert.That(counts, Is.EquivalentTo(new[] { eligible.Length, 0 }));

        await using var verify = OpenContext();
        var repeated = await new ToDoService(verify, TimeProvider.System)
            .AssignCalendarTasksAsync(entry.CalendarID, "admin");
        Assert.That(repeated, Is.Zero);
        var tasks = await verify.ToDos.AsNoTracking().ToListAsync();
        Assert.That(tasks.Select(t => t.UserId), Is.EquivalentTo(eligible));
        Assert.That(tasks.All(t => t.CalendarID == entry.CalendarID &&
            t.Status == ToDoStatus.Pending), Is.True);
    }
}
