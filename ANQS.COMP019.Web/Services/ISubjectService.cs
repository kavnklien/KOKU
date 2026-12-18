using ANQS.COMP019.Web.Models;

namespace ANQS.COMP019.Web.Services;

public sealed record SubjectOperationResult(
    bool Succeeded,
    string? ErrorField = null,
    string? ErrorMessage = null,
    int AddedCount = 0,
    int SkippedCount = 0);

/// <summary>
/// Manages Course Folders, Admin-managed courses with soft-archiving, Student "My Courses" queries,
/// and secure folder enrollment links in KokuDb.
/// </summary>
public interface ISubjectService
{
    /// <summary>Returns active courses inside active folders for pickers/filters (e.g., Calendar).</summary>
    Task<SubjectCatalogViewModel> GetCatalogAsync();

    /// <summary>Returns the full Admin catalog with Active/Archived folders, legacy courses, and share tokens.</summary>
    Task<SubjectCatalogViewModel> GetAdminCatalogAsync(string? tab = null, string? termFilter = null);

    /// <summary>Returns read-only enrolled active courses inside active folders for Students/Officers.</summary>
    Task<SubjectCatalogViewModel> GetStudentCoursesAsync(string userId);

    // Folder actions (Admin only)
    Task<SubjectOperationResult> CreateFolderAsync(CreateCourseFolderViewModel model);

    Task<SubjectOperationResult> EditFolderAsync(EditCourseFolderViewModel model);

    Task<SubjectOperationResult> ArchiveFolderAsync(int folderId);

    Task<SubjectOperationResult> RestoreFolderAsync(int folderId);

    Task<SubjectOperationResult> ToggleShareLinkAsync(int folderId, bool enabled);

    Task<SubjectOperationResult> RegenerateShareLinkAsync(int folderId);

    Task<SubjectOperationResult> DeleteFolderAsync(int folderId);

    // Course actions (Admin only)
    Task<SubjectOperationResult> CreateAsync(CreateSubjectViewModel model);

    Task<SubjectOperationResult> UpdateAsync(EditSubjectViewModel model);

    Task<SubjectOperationResult> ArchiveAsync(string courseCode);

    Task<SubjectOperationResult> RestoreAsync(string courseCode);

    Task<SubjectOperationResult> DeleteAsync(string courseCode);

    // Unique student folder join link (/Courses/Join/{token})
    Task<CourseFolderJoinViewModel> GetJoinFolderAsync(string token, string? currentUserId, bool isActiveUser);

    Task<SubjectOperationResult> JoinFolderAsync(
        string token,
        string userId,
        string enrollmentMode,
        IReadOnlyList<string>? selectedCourseCodes);
}
