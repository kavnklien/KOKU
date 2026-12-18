using ANQS.COMP019.Web.Models;

namespace ANQS.COMP019.Web.Services;

public sealed record SubjectOperationResult(
    bool Succeeded,
    string? ErrorField = null,
    string? ErrorMessage = null);

/// <summary>
/// Manages Admin CRUD operations for expandable courses/subjects in KokuDb.
/// </summary>
public interface ISubjectService
{
    Task<SubjectCatalogViewModel> GetCatalogAsync();

    Task<SubjectOperationResult> CreateAsync(CreateSubjectViewModel model);

    Task<SubjectOperationResult> UpdateAsync(EditSubjectViewModel model);

    Task<SubjectOperationResult> DeleteAsync(string courseCode);
}
