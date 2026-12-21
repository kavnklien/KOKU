using System.ComponentModel.DataAnnotations;

namespace ANQS.COMP019.Web.Models;

public sealed class SubjectOptionItem
{
    public string CourseCode { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public bool IsEnrolled { get; init; }
}

public sealed class RequestStudentNumberChangeViewModel
{
    private string _requestedStudentNumber = string.Empty;

    [Required(ErrorMessage = "Enter your new Student Number.")]
    [RegularExpression(@"^\d{4}-\d{5}-[A-Z]{2}-\d$", ErrorMessage = "Use the format 0000-00000-MN-0.")]
    [Display(Name = "New Student Number")]
    public string RequestedStudentNumber
    {
        get => _requestedStudentNumber;
        set => _requestedStudentNumber = value?.Trim().ToUpperInvariant() ?? string.Empty;
    }
}

public sealed class UpdateEnrollmentsViewModel
{
    [Required(ErrorMessage = "Select your enrollment status.")]
    [RegularExpression("^(Regular|Irregular)$", ErrorMessage = "Select Regular or Irregular.")]
    [Display(Name = "Enrollment Status")]
    public string EnrollmentStatus { get; set; } = RegisterViewModel.Regular;

    public List<string> SelectedSubjects { get; set; } = [];
}

public sealed record PendingEnrollmentChangeViewModel(
    string RequestedStanding,
    IReadOnlyList<string> RequestedCourses,
    string RequestedAtDisplay);

public sealed class SettingsPageViewModel
{
    public string FullName { get; init; } = string.Empty;
    public string StudentID { get; init; } = string.Empty;
    public string? PendingStudentNumber { get; init; }
    public DateTimeOffset? PendingStudentNumberRequestedAt { get; init; }
    public bool HasPendingPasswordChange { get; init; }
    public string? PendingPasswordRequestedAtDisplay { get; init; }
    public PendingEnrollmentChangeViewModel? PendingEnrollmentChange { get; init; }
    public bool OpenEnrollmentEditor { get; init; }
    public string RoleLabel { get; init; } = string.Empty;
    public string AccountStatus { get; init; } = string.Empty;
    public bool IsAdmin { get; init; }
    public int TotalCoursesCount { get; init; }
    public int EnrolledCount { get; init; }

    public RequestStudentNumberChangeViewModel StudentNumberForm { get; init; } = new();
    public UpdateEnrollmentsViewModel EnrollmentForm { get; init; } = new();
    public IReadOnlyList<SubjectOptionItem> AvailableSubjects { get; init; } = [];
}
