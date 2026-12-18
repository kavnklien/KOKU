using System.Security.Cryptography;
using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace ANQS.COMP019.Web.Services;

/// <summary>
/// Implements asynchronous EF Core operations for Course Folders, Soft-Archived Courses,
/// Student "My Courses" views, and unique folder share links.
/// </summary>
public sealed class SubjectService(
    ApplicationDbContext dbContext,
    TimeProvider timeProvider) : ISubjectService
{
    public async Task<SubjectCatalogViewModel> GetCatalogAsync()
    {
        var activeSubjects = await dbContext.Subjects
            .AsNoTracking()
            .Include(s => s.CourseFolder)
            .Where(s => !s.IsArchived && (s.CourseFolder == null || !s.CourseFolder.IsArchived))
            .OrderBy(s => s.CourseCode)
            .ToListAsync();

        var items = activeSubjects
            .Select(s => new SubjectSummaryItem
            {
                CourseCode = s.CourseCode,
                CourseTitle = s.CourseTitle,
                InstructorName = s.InstructorName,
                CourseFolderId = s.CourseFolderId,
                FolderLabel = s.CourseFolder is null
                    ? null
                    : $"{s.CourseFolder.SectionName} · AY {s.CourseFolder.AcademicYear} · {s.CourseFolder.Semester}",
                IsArchived = s.IsArchived,
                IsFolderArchived = s.CourseFolder?.IsArchived ?? false
            })
            .ToList();

        return new SubjectCatalogViewModel
        {
            Subjects = items,
            ActiveCourseCount = items.Count,
            NewSubject = new CreateSubjectViewModel()
        };
    }

    public async Task<SubjectCatalogViewModel> GetAdminCatalogAsync(string? tab = null, string? termFilter = null)
    {
        var normalizedTab = string.Equals(tab, "archived", StringComparison.OrdinalIgnoreCase)
            ? "archived"
            : "active";
        var normalizedTerm = string.IsNullOrWhiteSpace(termFilter) ? null : termFilter.Trim();

        var folders = await dbContext.CourseFolders
            .AsNoTracking()
            .ToListAsync();

        var subjects = await dbContext.Subjects
            .AsNoTracking()
            .Include(s => s.CourseFolder)
            .OrderBy(s => s.CourseCode)
            .ToListAsync();

        var enrollmentCounts = await dbContext.StudentSubjects
            .AsNoTracking()
            .GroupBy(ss => ss.CourseCode)
            .Select(g => new { CourseCode = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CourseCode, x => x.Count, StringComparer.OrdinalIgnoreCase);

        var announcementCounts = await dbContext.Announcements
            .AsNoTracking()
            .Where(a => a.CourseCode != null)
            .GroupBy(a => a.CourseCode!)
            .Select(g => new { CourseCode = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CourseCode, x => x.Count, StringComparer.OrdinalIgnoreCase);

        var calendarCounts = await dbContext.Calendars
            .AsNoTracking()
            .Where(c => c.CourseCode != null)
            .GroupBy(c => c.CourseCode!)
            .Select(g => new { CourseCode = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CourseCode, x => x.Count, StringComparer.OrdinalIgnoreCase);

        var regularStudentCount = await dbContext.Users
            .AsNoTracking()
            .CountAsync(u =>
                u.IsApproved &&
                u.AccountStatus == "ACTIVE" &&
                u.EnrollmentStatus == RegisterViewModel.Regular);

        var subjectsByFolder = subjects
            .Where(s => s.CourseFolderId.HasValue)
            .GroupBy(s => s.CourseFolderId!.Value)
            .ToDictionary(
                g => g.Key,
                g => g.Select(s => MapSubjectSummary(s, enrollmentCounts, announcementCounts, calendarCounts)).ToList());

        var orderedFolders = folders
            .OrderByDescending(f => f.AcademicYear, StringComparer.OrdinalIgnoreCase)
            .ThenByDescending(f => CourseSemesterOptions.SortOrder(f.Semester))
            .ThenBy(f => f.SectionName, StringComparer.OrdinalIgnoreCase)
            .Select(f => new CourseFolderSummaryItem
            {
                Id = f.Id,
                SectionName = f.SectionName,
                AcademicYear = f.AcademicYear,
                Semester = f.Semester,
                ShareToken = f.ShareToken,
                IsShareLinkEnabled = f.IsShareLinkEnabled,
                IsArchived = f.IsArchived,
                ArchivedAtDisplay = FormatArchivedDate(f.ArchivedAt),
                Courses = subjectsByFolder.GetValueOrDefault(f.Id) ?? []
            })
            .ToList();

        var termOptions = orderedFolders
            .Select(f => f.DisplayLabel)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var filteredFolders = normalizedTerm is null
            ? orderedFolders
            : orderedFolders
                .Where(f => string.Equals(f.DisplayLabel, normalizedTerm, StringComparison.OrdinalIgnoreCase))
                .ToList();

        var activeFolders = filteredFolders.Where(f => !f.IsArchived).ToList();
        var archivedFolders = filteredFolders.Where(f => f.IsArchived).ToList();

        var unassignedAll = subjects
            .Where(s => !s.CourseFolderId.HasValue)
            .Select(s => MapSubjectSummary(s, enrollmentCounts, announcementCounts, calendarCounts))
            .ToList();

        var activeCatalogItems = subjects
            .Where(s => !s.IsArchived && (s.CourseFolder == null || !s.CourseFolder.IsArchived))
            .Select(s => MapSubjectSummary(s, enrollmentCounts, announcementCounts, calendarCounts))
            .ToList();

        var archivedCourseCount = subjects.Count(s => s.IsArchived || (s.CourseFolder != null && s.CourseFolder.IsArchived));

        return new SubjectCatalogViewModel
        {
            IsAdmin = true,
            ActiveTab = normalizedTab,
            TermFilter = normalizedTerm,
            Subjects = activeCatalogItems,
            ActiveFolders = activeFolders,
            ArchivedFolders = archivedFolders,
            UnassignedActiveCourses = unassignedAll.Where(s => !s.IsArchived).ToList(),
            UnassignedArchivedCourses = unassignedAll.Where(s => s.IsArchived).ToList(),
            TermFilterOptions = termOptions,
            ActiveFolderCount = orderedFolders.Count(f => !f.IsArchived),
            ArchivedFolderCount = orderedFolders.Count(f => f.IsArchived),
            ActiveCourseCount = activeCatalogItems.Count,
            ArchivedCourseCount = archivedCourseCount,
            RegularStudentCount = regularStudentCount,
            NewSubject = new CreateSubjectViewModel(),
            NewFolder = new CreateCourseFolderViewModel()
        };
    }

    public async Task<SubjectCatalogViewModel> GetStudentCoursesAsync(string userId)
    {
        var enrollmentStatus = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.EnrollmentStatus)
            .FirstOrDefaultAsync() ?? RegisterViewModel.Regular;

        // Non-Admin visibility: ONLY active courses inside active folders where this user is enrolled.
        var enrolledSubjects = await dbContext.StudentSubjects
            .AsNoTracking()
            .Where(ss => ss.UserId == userId)
            .Include(ss => ss.Subject)
            .ThenInclude(s => s.CourseFolder)
            .Select(ss => ss.Subject)
            .Where(s => !s.IsArchived && (s.CourseFolder == null || !s.CourseFolder.IsArchived))
            .OrderBy(s => s.CourseCode)
            .ToListAsync();

        var groups = enrolledSubjects
            .GroupBy(s => s.CourseFolderId)
            .Select(g =>
            {
                var folder = g.First().CourseFolder;
                return new
                {
                    AcademicYear = folder?.AcademicYear ?? string.Empty,
                    SemesterRank = CourseSemesterOptions.SortOrder(folder?.Semester),
                    SectionName = folder?.SectionName ?? "ZZZ",
                    Group = new StudentCourseFolderGroup
                    {
                        FolderId = folder?.Id,
                        SectionName = folder?.SectionName ?? string.Empty,
                        AcademicYear = folder?.AcademicYear ?? string.Empty,
                        Semester = folder?.Semester ?? string.Empty,
                        Courses = g
                            .OrderBy(c => c.CourseCode, StringComparer.OrdinalIgnoreCase)
                            .Select(c => new StudentEnrolledCourseItem
                            {
                                CourseCode = c.CourseCode,
                                CourseTitle = c.CourseTitle,
                                InstructorName = c.InstructorName
                            })
                            .ToList()
                    }
                };
            })
            .OrderByDescending(x => x.Group.FolderId.HasValue)
            .ThenByDescending(x => x.AcademicYear, StringComparer.OrdinalIgnoreCase)
            .ThenByDescending(x => x.SemesterRank)
            .ThenBy(x => x.SectionName, StringComparer.OrdinalIgnoreCase)
            .Select(x => x.Group)
            .ToList();

        return new SubjectCatalogViewModel
        {
            IsAdmin = false,
            StudentEnrollmentStatus = enrollmentStatus,
            StudentEnrolledFolders = groups
        };
    }

    public async Task<SubjectOperationResult> CreateFolderAsync(CreateCourseFolderViewModel model)
    {
        if (!CourseSemesterOptions.All.Contains(model.Semester, StringComparer.Ordinal))
        {
            return new SubjectOperationResult(
                Succeeded: false,
                ErrorField: nameof(CreateCourseFolderViewModel.Semester),
                ErrorMessage: "Select a valid semester (1st Semester, 2nd Semester, or Summer).");
        }

        var duplicate = await dbContext.CourseFolders.AnyAsync(f =>
            f.SectionName == model.SectionName &&
            f.AcademicYear == model.AcademicYear &&
            f.Semester == model.Semester);

        if (duplicate)
        {
            return new SubjectOperationResult(
                Succeeded: false,
                ErrorField: nameof(CreateCourseFolderViewModel.SectionName),
                ErrorMessage: $"A folder for '{model.SectionName} · AY {model.AcademicYear} · {model.Semester}' already exists.");
        }

        var token = await GenerateUniqueShareTokenAsync();
        var folder = new CourseFolder
        {
            SectionName = model.SectionName,
            AcademicYear = model.AcademicYear,
            Semester = model.Semester,
            ShareToken = token,
            IsShareLinkEnabled = true,
            IsArchived = false,
            CreatedAt = timeProvider.GetUtcNow()
        };

        dbContext.CourseFolders.Add(folder);
        await dbContext.SaveChangesAsync();
        return new SubjectOperationResult(Succeeded: true);
    }

    public async Task<SubjectOperationResult> EditFolderAsync(EditCourseFolderViewModel model)
    {
        if (!CourseSemesterOptions.All.Contains(model.Semester, StringComparer.Ordinal))
        {
            return new SubjectOperationResult(
                Succeeded: false,
                ErrorMessage: "Select a valid semester (1st Semester, 2nd Semester, or Summer).");
        }

        var folder = await dbContext.CourseFolders.FindAsync(model.Id);
        if (folder is null)
        {
            return new SubjectOperationResult(Succeeded: false, ErrorMessage: "Course folder was not found.");
        }

        var duplicate = await dbContext.CourseFolders.AnyAsync(f =>
            f.Id != model.Id &&
            f.SectionName == model.SectionName &&
            f.AcademicYear == model.AcademicYear &&
            f.Semester == model.Semester);

        if (duplicate)
        {
            return new SubjectOperationResult(
                Succeeded: false,
                ErrorMessage: $"A folder for '{model.SectionName} · AY {model.AcademicYear} · {model.Semester}' already exists.");
        }

        folder.SectionName = model.SectionName;
        folder.AcademicYear = model.AcademicYear;
        folder.Semester = model.Semester;
        await dbContext.SaveChangesAsync();
        return new SubjectOperationResult(Succeeded: true);
    }

    public async Task<SubjectOperationResult> ArchiveFolderAsync(int folderId)
    {
        var folder = await dbContext.CourseFolders.FindAsync(folderId);
        if (folder is null)
        {
            return new SubjectOperationResult(Succeeded: false, ErrorMessage: "Course folder was not found.");
        }

        if (folder.IsArchived)
        {
            return new SubjectOperationResult(Succeeded: true);
        }

        folder.IsArchived = true;
        folder.ArchivedAt = timeProvider.GetUtcNow();
        folder.IsShareLinkEnabled = false;
        await dbContext.SaveChangesAsync();
        return new SubjectOperationResult(Succeeded: true);
    }

    public async Task<SubjectOperationResult> RestoreFolderAsync(int folderId)
    {
        var folder = await dbContext.CourseFolders.FindAsync(folderId);
        if (folder is null)
        {
            return new SubjectOperationResult(Succeeded: false, ErrorMessage: "Course folder was not found.");
        }

        if (!folder.IsArchived)
        {
            return new SubjectOperationResult(Succeeded: true);
        }

        folder.IsArchived = false;
        folder.ArchivedAt = null;
        await dbContext.SaveChangesAsync();
        return new SubjectOperationResult(Succeeded: true);
    }

    public async Task<SubjectOperationResult> ToggleShareLinkAsync(int folderId, bool enabled)
    {
        var folder = await dbContext.CourseFolders.FindAsync(folderId);
        if (folder is null)
        {
            return new SubjectOperationResult(Succeeded: false, ErrorMessage: "Course folder was not found.");
        }

        if (enabled && folder.IsArchived)
        {
            return new SubjectOperationResult(
                Succeeded: false,
                ErrorMessage: "Restore the folder before enabling its enrollment link.");
        }

        folder.IsShareLinkEnabled = enabled;
        await dbContext.SaveChangesAsync();
        return new SubjectOperationResult(Succeeded: true);
    }

    public async Task<SubjectOperationResult> RegenerateShareLinkAsync(int folderId)
    {
        var folder = await dbContext.CourseFolders.FindAsync(folderId);
        if (folder is null)
        {
            return new SubjectOperationResult(Succeeded: false, ErrorMessage: "Course folder was not found.");
        }

        folder.ShareToken = await GenerateUniqueShareTokenAsync();
        await dbContext.SaveChangesAsync();
        return new SubjectOperationResult(Succeeded: true);
    }

    public async Task<SubjectOperationResult> DeleteFolderAsync(int folderId)
    {
        var folder = await dbContext.CourseFolders.FindAsync(folderId);
        if (folder is null)
        {
            return new SubjectOperationResult(Succeeded: false, ErrorMessage: "Course folder was not found.");
        }

        var courseCount = await dbContext.Subjects.CountAsync(s => s.CourseFolderId == folderId);
        if (courseCount > 0)
        {
            return new SubjectOperationResult(
                Succeeded: false,
                ErrorMessage: $"Cannot delete '{folder.SectionName} · AY {folder.AcademicYear} · {folder.Semester}' because it still contains {courseCount} course(s). Archive the folder instead, or move/delete its courses first.");
        }

        dbContext.CourseFolders.Remove(folder);
        await dbContext.SaveChangesAsync();
        return new SubjectOperationResult(Succeeded: true);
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
                ErrorMessage: $"Course '{courseCode}' already exists in the catalog.");
        }

        CourseFolder? targetFolder = null;
        if (model.CourseFolderId.HasValue)
        {
            targetFolder = await dbContext.CourseFolders.FindAsync(model.CourseFolderId.Value);
            if (targetFolder is null)
            {
                return new SubjectOperationResult(
                    Succeeded: false,
                    ErrorField: nameof(CreateSubjectViewModel.CourseFolderId),
                    ErrorMessage: "Selected folder was not found.");
            }

            if (targetFolder.IsArchived)
            {
                return new SubjectOperationResult(
                    Succeeded: false,
                    ErrorField: nameof(CreateSubjectViewModel.CourseFolderId),
                    ErrorMessage: "Cannot add a new course to an archived folder. Restore the folder first.");
            }
        }

        var subject = new Subject
        {
            CourseCode = courseCode,
            CourseTitle = model.CourseTitle,
            InstructorName = NormalizeInstructorName(model.InstructorName),
            CourseFolderId = targetFolder?.Id,
            IsArchived = false
        };

        dbContext.Subjects.Add(subject);

        // Auto-enroll Regular students ONLY for active courses inside active folders.
        var isActiveFolder = targetFolder is null || !targetFolder.IsArchived;
        if (model.AutoEnrollRegularStudents && !subject.IsArchived && isActiveFolder)
        {
            var regularUserIds = await dbContext.Users
                .Where(u =>
                    u.IsApproved &&
                    u.AccountStatus == "ACTIVE" &&
                    u.EnrollmentStatus == RegisterViewModel.Regular)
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

        if (model.CourseFolderId.HasValue)
        {
            var folderExists = await dbContext.CourseFolders
                .AnyAsync(f => f.Id == model.CourseFolderId.Value);
            if (!folderExists)
            {
                return new SubjectOperationResult(
                    Succeeded: false,
                    ErrorMessage: "Selected folder was not found.");
            }
        }

        subject.CourseTitle = model.CourseTitle;
        subject.InstructorName = NormalizeInstructorName(model.InstructorName);
        subject.CourseFolderId = model.CourseFolderId;
        await dbContext.SaveChangesAsync();

        return new SubjectOperationResult(Succeeded: true);
    }

    public async Task<SubjectOperationResult> ArchiveAsync(string courseCode)
    {
        var normalizedCode = courseCode.Trim().ToUpperInvariant();
        var subject = await dbContext.Subjects.FindAsync(normalizedCode);
        if (subject is null)
        {
            return new SubjectOperationResult(
                Succeeded: false,
                ErrorMessage: $"Course '{normalizedCode}' was not found.");
        }

        if (subject.IsArchived)
        {
            return new SubjectOperationResult(Succeeded: true);
        }

        subject.IsArchived = true;
        subject.ArchivedAt = timeProvider.GetUtcNow();
        await dbContext.SaveChangesAsync();
        return new SubjectOperationResult(Succeeded: true);
    }

    public async Task<SubjectOperationResult> RestoreAsync(string courseCode)
    {
        var normalizedCode = courseCode.Trim().ToUpperInvariant();
        var subject = await dbContext.Subjects
            .Include(s => s.CourseFolder)
            .FirstOrDefaultAsync(s => s.CourseCode == normalizedCode);

        if (subject is null)
        {
            return new SubjectOperationResult(
                Succeeded: false,
                ErrorMessage: $"Course '{normalizedCode}' was not found.");
        }

        if (subject.CourseFolder is { IsArchived: true })
        {
            return new SubjectOperationResult(
                Succeeded: false,
                ErrorMessage: $"Restore folder '{subject.CourseFolder.SectionName} · AY {subject.CourseFolder.AcademicYear} · {subject.CourseFolder.Semester}' first before restoring '{normalizedCode}'.");
        }

        if (!subject.IsArchived)
        {
            return new SubjectOperationResult(Succeeded: true);
        }

        subject.IsArchived = false;
        subject.ArchivedAt = null;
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
                    $"{enrolledCount} enrollment(s), {announcementCount} announcement(s), " +
                    $"and {calendarCount} calendar item(s). Archive the course instead to hide it while preserving history.");
        }

        dbContext.Subjects.Remove(subject);
        await dbContext.SaveChangesAsync();

        return new SubjectOperationResult(Succeeded: true);
    }

    public async Task<CourseFolderJoinViewModel> GetJoinFolderAsync(
        string token,
        string? currentUserId,
        bool isActiveUser)
    {
        var trimmed = token?.Trim() ?? string.Empty;
        if (trimmed.Length == 0 || trimmed.Length > 64)
        {
            return new CourseFolderJoinViewModel
            {
                IsValid = false,
                InactiveReason = "This enrollment link is no longer active.",
                IsSignedIn = !string.IsNullOrEmpty(currentUserId),
                IsActiveUser = isActiveUser
            };
        }

        var folder = await dbContext.CourseFolders
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.ShareToken == trimmed);

        if (folder is null || folder.IsArchived || !folder.IsShareLinkEnabled)
        {
            return new CourseFolderJoinViewModel
            {
                IsValid = false,
                InactiveReason = "This enrollment link is no longer active.",
                IsSignedIn = !string.IsNullOrEmpty(currentUserId),
                IsActiveUser = isActiveUser
            };
        }

        var activeCourses = await dbContext.Subjects
            .AsNoTracking()
            .Where(s => s.CourseFolderId == folder.Id && !s.IsArchived)
            .OrderBy(s => s.CourseCode)
            .Select(s => new { s.CourseCode, s.CourseTitle, s.InstructorName })
            .ToListAsync();

        var alreadyEnrolledSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrEmpty(currentUserId) && isActiveUser)
        {
            var enrolled = await dbContext.StudentSubjects
                .AsNoTracking()
                .Where(ss => ss.UserId == currentUserId)
                .Select(ss => ss.CourseCode)
                .ToListAsync();

            foreach (var code in enrolled)
            {
                alreadyEnrolledSet.Add(code);
            }
        }

        return new CourseFolderJoinViewModel
        {
            IsValid = true,
            ShareToken = folder.ShareToken,
            SectionName = folder.SectionName,
            AcademicYear = folder.AcademicYear,
            Semester = folder.Semester,
            IsSignedIn = !string.IsNullOrEmpty(currentUserId),
            IsActiveUser = isActiveUser,
            // Default to Regular (Enroll in all active courses) for streamlined 1-click enrollment.
            EnrollmentMode = RegisterViewModel.Regular,
            Courses = activeCourses
                .Select(c => new JoinCourseOption
                {
                    CourseCode = c.CourseCode,
                    CourseTitle = c.CourseTitle,
                    // Faculty privacy: expose InstructorName ONLY to signed-in active/approved users.
                    InstructorName = isActiveUser ? c.InstructorName : null,
                    AlreadyEnrolled = alreadyEnrolledSet.Contains(c.CourseCode)
                })
                .ToList()
        };
    }

    public async Task<SubjectOperationResult> JoinFolderAsync(
        string token,
        string userId,
        string enrollmentMode,
        IReadOnlyList<string>? selectedCourseCodes)
    {
        var trimmed = token?.Trim() ?? string.Empty;
        var folder = await dbContext.CourseFolders
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.ShareToken == trimmed);

        if (folder is null || folder.IsArchived || !folder.IsShareLinkEnabled)
        {
            return new SubjectOperationResult(
                Succeeded: false,
                ErrorMessage: "This enrollment link is no longer active.");
        }

        var activeFolderCodes = await dbContext.Subjects
            .AsNoTracking()
            .Where(s => s.CourseFolderId == folder.Id && !s.IsArchived)
            .Select(s => s.CourseCode)
            .ToListAsync();

        if (activeFolderCodes.Count == 0)
        {
            return new SubjectOperationResult(
                Succeeded: false,
                ErrorMessage: "This folder does not have any active courses available to enroll in yet.");
        }

        var isIrregularMode = string.Equals(
            enrollmentMode,
            RegisterViewModel.Irregular,
            StringComparison.OrdinalIgnoreCase);

        List<string> requestedCodes;
        if (isIrregularMode)
        {
            var pickedSet = new HashSet<string>(
                (selectedCourseCodes ?? []).Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()),
                StringComparer.OrdinalIgnoreCase);

            requestedCodes = activeFolderCodes
                .Where(pickedSet.Contains)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (requestedCodes.Count == 0)
            {
                return new SubjectOperationResult(
                    Succeeded: false,
                    ErrorMessage: "Select at least one course to enroll in.");
            }
        }
        else
        {
            requestedCodes = activeFolderCodes
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        // Idempotent enrollment: add missing courses only; never silently delete other active enrollments.
        var existingCodes = await dbContext.StudentSubjects
            .Where(ss => ss.UserId == userId)
            .Select(ss => ss.CourseCode)
            .ToListAsync();

        var existingSet = new HashSet<string>(existingCodes, StringComparer.OrdinalIgnoreCase);
        var toAdd = requestedCodes.Where(c => !existingSet.Contains(c)).ToList();
        var skipped = requestedCodes.Count - toAdd.Count;

        foreach (var code in toAdd)
        {
            dbContext.StudentSubjects.Add(new StudentSubject
            {
                UserId = userId,
                CourseCode = code
            });
        }

        if (toAdd.Count > 0)
        {
            await dbContext.SaveChangesAsync();
        }

        return new SubjectOperationResult(
            Succeeded: true,
            AddedCount: toAdd.Count,
            SkippedCount: skipped);
    }

    private const string ShareTokenAlphabet = "abcdefghijklmnopqrstuvwxyz0123456789";
    private const int ShareTokenLength = 12;

    private async Task<string> GenerateUniqueShareTokenAsync()
    {
        for (var attempt = 0; attempt < 8; attempt++)
        {
            var chars = new char[ShareTokenLength];
            for (var i = 0; i < ShareTokenLength; i++)
            {
                chars[i] = ShareTokenAlphabet[RandomNumberGenerator.GetInt32(ShareTokenAlphabet.Length)];
            }

            var token = new string(chars);
            if (!await dbContext.CourseFolders.AnyAsync(f => f.ShareToken == token))
            {
                return token;
            }
        }

        return Guid.NewGuid().ToString("N")[..ShareTokenLength];
    }

    private static SubjectSummaryItem MapSubjectSummary(
        Subject s,
        Dictionary<string, int> enrollmentCounts,
        Dictionary<string, int> announcementCounts,
        Dictionary<string, int> calendarCounts) =>
        new()
        {
            CourseCode = s.CourseCode,
            CourseTitle = s.CourseTitle,
            InstructorName = s.InstructorName,
            CourseFolderId = s.CourseFolderId,
            FolderLabel = s.CourseFolder is null
                ? null
                : $"{s.CourseFolder.SectionName} · AY {s.CourseFolder.AcademicYear} · {s.CourseFolder.Semester}",
            IsArchived = s.IsArchived,
            IsFolderArchived = s.CourseFolder?.IsArchived ?? false,
            ArchivedAtDisplay = FormatArchivedDate(s.ArchivedAt),
            EnrolledStudentCount = enrollmentCounts.GetValueOrDefault(s.CourseCode),
            AnnouncementCount = announcementCounts.GetValueOrDefault(s.CourseCode),
            CalendarCount = calendarCounts.GetValueOrDefault(s.CourseCode)
        };

    private static string? NormalizeInstructorName(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? FormatArchivedDate(DateTimeOffset? archivedAt) =>
        archivedAt is DateTimeOffset dto
            ? KokuTime.ToManila(dto.UtcDateTime).ToString("MMM d, yyyy")
            : null;
}
