using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace ANQS.COMP019.Web.Services;

/// <summary>
/// Implements asynchronous EF Core CRUD operations for Admin-managed courses.
/// </summary>
public sealed class SubjectService(ApplicationDbContext dbContext) : ISubjectService
{
    public async Task<SubjectCatalogViewModel> GetCatalogAsync()
    {
        var subjects = await dbContext.Subjects
            .OrderBy(s => s.CourseCode)
            .ToListAsync();

        var enrollmentCounts = await dbContext.StudentSubjects
            .GroupBy(ss => ss.CourseCode)
            .Select(g => new { CourseCode = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CourseCode, x => x.Count, StringComparer.OrdinalIgnoreCase);

        var announcementCounts = await dbContext.Announcements
            .Where(a => a.CourseCode != null)
            .GroupBy(a => a.CourseCode!)
            .Select(g => new { CourseCode = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CourseCode, x => x.Count, StringComparer.OrdinalIgnoreCase);

        var calendarCounts = await dbContext.Calendars
            .Where(c => c.CourseCode != null)
            .GroupBy(c => c.CourseCode!)
            .Select(g => new { CourseCode = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CourseCode, x => x.Count, StringComparer.OrdinalIgnoreCase);

        var regularStudentCount = await dbContext.Users
            .CountAsync(u => u.EnrollmentStatus == RegisterViewModel.Regular);

        var items = subjects
            .Select(s => new SubjectSummaryItem
            {
                CourseCode = s.CourseCode,
                CourseTitle = s.CourseTitle,
                EnrolledStudentCount = enrollmentCounts.GetValueOrDefault(s.CourseCode),
                AnnouncementCount = announcementCounts.GetValueOrDefault(s.CourseCode),
                CalendarCount = calendarCounts.GetValueOrDefault(s.CourseCode)
            })
            .ToList();

        return new SubjectCatalogViewModel
        {
            Subjects = items,
            NewSubject = new CreateSubjectViewModel(),
            RegularStudentCount = regularStudentCount
        };
    }

    public async Task<SubjectOperationResult> CreateAsync(CreateSubjectViewModel model)
    {
        var courseCode = model.CourseCode;
        var exists = await dbContext.Subjects
            .AnyAsync(s => s.CourseCode == courseCode);

        if (exists)
        {
            return new SubjectOperationResult(
                Succeeded: false,
                ErrorField: nameof(CreateSubjectViewModel.CourseCode),
                ErrorMessage: $"Course '{courseCode}' already exists.");
        }

        var subject = new Subject
        {
            CourseCode = courseCode,
            CourseTitle = model.CourseTitle
        };

        dbContext.Subjects.Add(subject);

        if (model.AutoEnrollRegularStudents)
        {
            var regularUserIds = await dbContext.Users
                .Where(u => u.EnrollmentStatus == RegisterViewModel.Regular)
                .Select(u => u.Id)
                .ToListAsync();

            foreach (var userId in regularUserIds)
            {
                dbContext.StudentSubjects.Add(new StudentSubject
                {
                    UserId = userId,
                    CourseCode = courseCode
                });
            }
        }

        await dbContext.SaveChangesAsync();
        return new SubjectOperationResult(Succeeded: true);
    }

    public async Task<SubjectOperationResult> UpdateAsync(EditSubjectViewModel model)
    {
        var subject = await dbContext.Subjects.FindAsync(model.CourseCode);
        if (subject is null)
        {
            return new SubjectOperationResult(
                Succeeded: false,
                ErrorMessage: $"Course '{model.CourseCode}' was not found.");
        }

        subject.CourseTitle = model.CourseTitle;
        await dbContext.SaveChangesAsync();

        return new SubjectOperationResult(Succeeded: true);
    }

    public async Task<SubjectOperationResult> DeleteAsync(string courseCode)
    {
        var normalizedCode = courseCode.Trim().ToUpperInvariant();
        var subject = await dbContext.Subjects.FindAsync(normalizedCode);

        if (subject is null)
        {
            return new SubjectOperationResult(
                Succeeded: false,
                ErrorMessage: $"Course '{normalizedCode}' was not found.");
        }

        var enrolledCount = await dbContext.StudentSubjects
            .CountAsync(ss => ss.CourseCode == normalizedCode);
        var announcementCount = await dbContext.Announcements
            .CountAsync(a => a.CourseCode == normalizedCode);
        var calendarCount = await dbContext.Calendars
            .CountAsync(c => c.CourseCode == normalizedCode);

        if (enrolledCount > 0 || announcementCount > 0 || calendarCount > 0)
        {
            return new SubjectOperationResult(
                Succeeded: false,
                ErrorMessage:
                    $"Cannot delete '{normalizedCode}' because it is still referenced by " +
                    $"{enrolledCount} student enrollment(s), {announcementCount} announcement(s), " +
                    $"and {calendarCount} calendar item(s).");
        }

        dbContext.Subjects.Remove(subject);
        await dbContext.SaveChangesAsync();

        return new SubjectOperationResult(Succeeded: true);
    }
}
