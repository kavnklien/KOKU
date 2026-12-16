using System.ComponentModel.DataAnnotations;

namespace ANQS.COMP019.Web.Models;

public sealed class SubjectOptionItem
{
    public string CourseCode { get; init; } = string.Empty;
    public string CourseTitle { get; init; } = string.Empty;
    public bool IsEnrolled { get; init; }
}

public sealed class UpdateUsernameViewModel
{
    private string _userName = string.Empty;

    [Required(ErrorMessage = "Enter a username.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 50 characters.")]
    [RegularExpression(
        @"^[A-Za-z0-9._\-]+$",
        ErrorMessage = "Username can only contain letters, numbers, dots, hyphens, and underscores.")]
    [Display(Name = "Username")]
    public string UserName
    {
        get => _userName;
        set => _userName = value?.Trim() ?? string.Empty;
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

public sealed class SettingsPageViewModel
{
    public string FullName { get; init; } = string.Empty;
    public string StudentID { get; init; } = string.Empty;
    public string RoleLabel { get; init; } = string.Empty;
    public string AccountStatus { get; init; } = string.Empty;
    public bool IsAdmin { get; init; }
    public int TotalCoursesCount { get; init; }
    public int EnrolledCount { get; init; }

    public UpdateUsernameViewModel UsernameForm { get; init; } = new();
    public UpdateEnrollmentsViewModel EnrollmentForm { get; init; } = new();
    public IReadOnlyList<SubjectOptionItem> AvailableSubjects { get; init; } = [];
}
