using System.ComponentModel.DataAnnotations;

namespace ANQS.COMP019.Web.Models;

public static class CourseSemesterOptions
{
    public static readonly IReadOnlyList<string> All =
    [
        "1st Semester",
        "2nd Semester",
        "Summer"
    ];

    public static int SortOrder(string? semester) => semester?.Trim() switch
    {
        "Summer" => 3,
        "2nd Semester" => 2,
        "1st Semester" => 1,
        _ => 0
    };
}

public sealed class SubjectSummaryItem
{
    public string CourseCode { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public string? InstructorName { get; init; }
    public int? CourseFolderId { get; init; }
    public string? FolderLabel { get; init; }
    public bool IsArchived { get; init; }
    public bool IsFolderArchived { get; init; }
    public string? ArchivedAtDisplay { get; init; }
    public int EnrolledStudentCount { get; init; }
    public int AnnouncementCount { get; init; }
    public int CalendarCount { get; init; }

    public int TotalReferences => EnrolledStudentCount + AnnouncementCount + CalendarCount;
    public bool CanDelete => TotalReferences == 0;
}

public sealed class CourseFolderSummaryItem
{
    public int Id { get; init; }
    public string SectionName { get; init; } = string.Empty;
    public string AcademicYear { get; init; } = string.Empty;
    public string Semester { get; init; } = string.Empty;
    public string ShareToken { get; init; } = string.Empty;
    public bool IsShareLinkEnabled { get; init; }
    public bool IsArchived { get; init; }
    public string? ArchivedAtDisplay { get; init; }
    public IReadOnlyList<SubjectSummaryItem> Courses { get; init; } = [];

    public string DisplayLabel => $"{SectionName} · AY {AcademicYear} · {Semester}";
    public string ShareSlug => CourseFolderSlug.Build(SectionName, AcademicYear, Semester);
    public string TermKey => $"{AcademicYear} · {Semester}";
    public int ActiveCourseCount => Courses.Count(c => !c.IsArchived);
    public int ArchivedCourseCount => Courses.Count(c => c.IsArchived);
    public int TotalCourseCount => Courses.Count;
    public bool CanDelete => TotalCourseCount == 0;
}

public sealed class CreateCourseFolderViewModel
{
    private string _sectionName = string.Empty;
    private string _academicYear = string.Empty;
    private string _semester = "1st Semester";

    [Required(ErrorMessage = "Enter a section name.")]
    [StringLength(40, ErrorMessage = "Section name must be 40 characters or fewer.")]
    [Display(Name = "Section")]
    public string SectionName
    {
        get => _sectionName;
        set => _sectionName = value?.Trim() ?? string.Empty;
    }

    [Required(ErrorMessage = "Enter an academic year (e.g. 2026-2027).")]
    [StringLength(20, ErrorMessage = "Academic year must be 20 characters or fewer.")]
    [Display(Name = "Academic Year")]
    public string AcademicYear
    {
        get => _academicYear;
        set => _academicYear = value?.Trim() ?? string.Empty;
    }

    [Required(ErrorMessage = "Select a semester.")]
    [StringLength(30, ErrorMessage = "Semester must be 30 characters or fewer.")]
    [Display(Name = "Semester")]
    public string Semester
    {
        get => _semester;
        set => _semester = value?.Trim() ?? string.Empty;
    }
}

public sealed class EditCourseFolderViewModel
{
    private string _sectionName = string.Empty;
    private string _academicYear = string.Empty;
    private string _semester = "1st Semester";

    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter a section name.")]
    [StringLength(40, ErrorMessage = "Section name must be 40 characters or fewer.")]
    [Display(Name = "Section")]
    public string SectionName
    {
        get => _sectionName;
        set => _sectionName = value?.Trim() ?? string.Empty;
    }

    [Required(ErrorMessage = "Enter an academic year (e.g. 2026-2027).")]
    [StringLength(20, ErrorMessage = "Academic year must be 20 characters or fewer.")]
    [Display(Name = "Academic Year")]
    public string AcademicYear
    {
        get => _academicYear;
        set => _academicYear = value?.Trim() ?? string.Empty;
    }

    [Required(ErrorMessage = "Select a semester.")]
    [StringLength(30, ErrorMessage = "Semester must be 30 characters or fewer.")]
    [Display(Name = "Semester")]
    public string Semester
    {
        get => _semester;
        set => _semester = value?.Trim() ?? string.Empty;
    }
}

public sealed class CreateSubjectViewModel
{
    private string _courseCode = string.Empty;
    private string _courseTitle = string.Empty;
    private string? _instructorName;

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

    [StringLength(120, ErrorMessage = "Instructor name must be 120 characters or fewer.")]
    [Display(Name = "Instructor / Professor (Optional)")]
    public string? InstructorName
    {
        get => _instructorName;
        set => _instructorName = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    [Display(Name = "Folder")]
    public int? CourseFolderId { get; set; }

    [Display(Name = "Auto-enroll existing Regular students")]
    public bool AutoEnrollRegularStudents { get; set; } = true;
}

public sealed class EditSubjectViewModel
{
    private string _courseCode = string.Empty;
    private string _courseTitle = string.Empty;
    private string? _instructorName;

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

    [StringLength(120, ErrorMessage = "Instructor name must be 120 characters or fewer.")]
    [Display(Name = "Instructor / Professor (Optional)")]
    public string? InstructorName
    {
        get => _instructorName;
        set => _instructorName = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    [Display(Name = "Folder")]
    public int? CourseFolderId { get; set; }
}

public sealed class StudentEnrolledCourseItem
{
    public string CourseCode { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public string? InstructorName { get; init; }
}

public sealed class StudentCourseFolderGroup
{
    public int? FolderId { get; init; }
    public string SectionName { get; init; } = string.Empty;
    public string AcademicYear { get; init; } = string.Empty;
    public string Semester { get; init; } = string.Empty;
    public bool IsLegacyGroup => FolderId is null;
    public string DisplayLabel => IsLegacyGroup
        ? "General Enrolled Courses"
        : $"{SectionName} · AY {AcademicYear} · {Semester}";
    public IReadOnlyList<StudentEnrolledCourseItem> Courses { get; init; } = [];
}

public sealed class SubjectCatalogViewModel
{
    public bool IsAdmin { get; init; }
    public string ActiveTab { get; init; } = "active";
    public string? TermFilter { get; init; }
    public IReadOnlyList<SubjectSummaryItem> Subjects { get; init; } = [];
    public IReadOnlyList<CourseFolderSummaryItem> ActiveFolders { get; init; } = [];
    public IReadOnlyList<CourseFolderSummaryItem> ArchivedFolders { get; init; } = [];
    public IReadOnlyList<SubjectSummaryItem> UnassignedActiveCourses { get; init; } = [];
    public IReadOnlyList<SubjectSummaryItem> UnassignedArchivedCourses { get; init; } = [];
    public IReadOnlyList<string> TermFilterOptions { get; init; } = [];
    public int ActiveFolderCount { get; init; }
    public int ArchivedFolderCount { get; init; }
    public int ActiveCourseCount { get; init; }
    public int ArchivedCourseCount { get; init; }
    public int RegularStudentCount { get; init; }

    public CreateSubjectViewModel NewSubject { get; init; } = new();
    public CreateCourseFolderViewModel NewFolder { get; init; } = new();

    // Non-Admin read-only "My Courses" view
    public string StudentEnrollmentStatus { get; init; } = RegisterViewModel.Regular;
    public IReadOnlyList<StudentCourseFolderGroup> StudentEnrolledFolders { get; init; } = [];
    public int TotalStudentEnrolledCourses => StudentEnrolledFolders.Sum(g => g.Courses.Count);
}

public sealed class JoinCourseOption
{
    public string CourseCode { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public string? InstructorName { get; init; }
    public bool AlreadyEnrolled { get; init; }
}

public sealed class CourseFolderJoinViewModel
{
    public bool IsValid { get; init; }
    public string? InactiveReason { get; init; }
    public string ShareToken { get; init; } = string.Empty;
    public string SectionName { get; init; } = string.Empty;
    public string AcademicYear { get; init; } = string.Empty;
    public string Semester { get; init; } = string.Empty;
    public bool IsSignedIn { get; init; }
    public bool IsActiveUser { get; init; }
    public string EnrollmentMode { get; init; } = RegisterViewModel.Regular;
    public IReadOnlyList<JoinCourseOption> Courses { get; init; } = [];

    public string DisplayLabel => $"{SectionName} · AY {AcademicYear} · {Semester}";
    public string ShareSlug => CourseFolderSlug.Build(SectionName, AcademicYear, Semester);
}
