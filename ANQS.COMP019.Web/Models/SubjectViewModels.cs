using System.ComponentModel.DataAnnotations;

namespace ANQS.COMP019.Web.Models;

public sealed class SubjectSummaryItem
{
    public string CourseCode { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public int EnrolledStudentCount { get; init; }
    public int AnnouncementCount { get; init; }
    public int CalendarCount { get; init; }

    public int TotalReferences => EnrolledStudentCount + AnnouncementCount + CalendarCount;
    public bool CanDelete => TotalReferences == 0;
}

public sealed class CreateSubjectViewModel
{
    private string _courseCode = string.Empty;
    private string _courseTitle = string.Empty;

    [Required(ErrorMessage = "Enter a course code.")]
    [StringLength(20, ErrorMessage = "Course code must be 20 characters or fewer.")]
    [Display(Name = "Course Code")]
    public string CourseCode
    {
        get => _courseCode;
        set => _courseCode = value?.Trim().ToUpperInvariant() ?? string.Empty;
    }

    [Required(ErrorMessage = "Enter a course title.")]
    [StringLength(150, ErrorMessage = "Course title must be 150 characters or fewer.")]
    [Display(Name = "Course Title")]
    public string CourseTitle
    {
        get => _courseTitle;
        set => _courseTitle = value?.Trim() ?? string.Empty;
    }

    [Display(Name = "Auto-enroll existing Regular students")]
    public bool AutoEnrollRegularStudents { get; set; } = true;
}

public sealed class EditSubjectViewModel
{
    private string _courseCode = string.Empty;
    private string _courseTitle = string.Empty;

    [Required(ErrorMessage = "Course code is required.")]
    [StringLength(20, ErrorMessage = "Course code must be 20 characters or fewer.")]
    public string CourseCode
    {
        get => _courseCode;
        set => _courseCode = value?.Trim().ToUpperInvariant() ?? string.Empty;
    }

    [Required(ErrorMessage = "Enter a course title.")]
    [StringLength(150, ErrorMessage = "Course title must be 150 characters or fewer.")]
    [Display(Name = "Course Title")]
    public string CourseTitle
    {
        get => _courseTitle;
        set => _courseTitle = value?.Trim() ?? string.Empty;
    }
}

public sealed class SubjectCatalogViewModel
{
    public IReadOnlyList<SubjectSummaryItem> Subjects { get; init; } = [];
    public CreateSubjectViewModel NewSubject { get; init; } = new();
    public int RegularStudentCount { get; init; }
}
