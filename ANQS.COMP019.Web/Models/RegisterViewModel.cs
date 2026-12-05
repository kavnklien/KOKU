using System.ComponentModel.DataAnnotations;

namespace ANQS.COMP019.Web.Models;

public class RegisterViewModel
{
    public const string Regular = "Regular";
    public const string Irregular = "Irregular";

    /// <summary>The eight BSCS 2-5 courses. A Regular student is automatically enrolled in all of them.</summary>
    public static readonly IReadOnlyList<string> AllSubjects =
    [
        "COMP 005", "COMP 006", "COMP 009", "COMP 019",
        "COSC 201", "MATH 018", "GEED 008", "PATHFIT 003"
    ];

    public static readonly IReadOnlyList<string> OfficerPositions =
    [
        "Vice President", "Secretary", "Treasurer", "Auditor",
        "Project Manager", "Creatives Head", "Social Media Manager"
    ];

    private string _firstName = string.Empty;
    private string _lastName = string.Empty;
    private string _studentNumber = string.Empty;

    // Names: letters (any language), spaces, hyphens, apostrophes and periods are all legitimate.
    private const string NamePattern = @"^[\p{L}\p{M}][\p{L}\p{M} .'\u2019\-]*$";

    [Required(ErrorMessage = "Enter your first name.")]
    [StringLength(50, ErrorMessage = "First name must be 50 characters or fewer.")]
    [RegularExpression(NamePattern, ErrorMessage = "First name can only contain letters, spaces, hyphens, apostrophes and periods.")]
    [Display(Name = "First Name")]
    public string FirstName { get => _firstName; set => _firstName = value?.Trim() ?? string.Empty; }

    [Required(ErrorMessage = "Enter your last name.")]
    [StringLength(50, ErrorMessage = "Last name must be 50 characters or fewer.")]
    [RegularExpression(NamePattern, ErrorMessage = "Last name can only contain letters, spaces, hyphens, apostrophes and periods.")]
    [Display(Name = "Last Name")]
    public string LastName { get => _lastName; set => _lastName = value?.Trim() ?? string.Empty; }

    // Trimmed and upper-cased while binding, so "  0000-00000-mn-0 " is stored as "0000-00000-MN-0".
    [Required(ErrorMessage = "Enter your Student Number.")]
    [RegularExpression(@"^\d{4}-\d{5}-[A-Z]{2}-\d$", ErrorMessage = "Use the format 0000-00000-MN-0.")]
    [Display(Name = "Student Number")]
    public string StudentNumber { get => _studentNumber; set => _studentNumber = value?.Trim().ToUpperInvariant() ?? string.Empty; }

    /// <summary>"Regular" (default) or "Irregular".</summary>
    [Required(ErrorMessage = "Select your enrollment status.")]
    [RegularExpression("^(Regular|Irregular)$", ErrorMessage = "Select Regular or Irregular.")]
    [Display(Name = "Enrollment Status")]
    public string EnrollmentStatus { get; set; } = Regular;

    /// <summary>false = Student (default), true = Class Officer.</summary>
    [Display(Name = "Role Type")]
    public bool IsOfficer { get; set; }

    /// <summary>Course codes ticked on the form. Only required (and only used) when EnrollmentStatus is Irregular.</summary>
    [RequiredSubjectsWhenIrregular]
    [Display(Name = "Enrolled subjects")]
    public List<string> SelectedSubjects { get; set; } = new();

    /// <summary>Only required (and only used) when IsOfficer is true.</summary>
    [RequiredPositionWhenOfficer]
    [Display(Name = "Officer Position")]
    public string? OfficerPosition { get; set; }

    // Mirrors the live "Password Requirements" panel: 8+ characters, 1 uppercase, 1 lowercase, 1 number/symbol.
    [Required(ErrorMessage = "Enter a password.")]
    [StringLength(100, ErrorMessage = "Password must be 100 characters or fewer.")]
    [PasswordRules]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirm your password.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    [Display(Name = "Confirm Password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Range(typeof(bool), "true", "true", ErrorMessage = "Please confirm that you are enrolled in BSCS 2-5.")]
    [Display(Name = "Enrollment confirmation")]
    public bool AcceptTerms { get; set; }

    /// <summary>
    /// What to save: all 8 subjects for Regular students, otherwise only the valid ticked ones.
    /// </summary>
    public IReadOnlyList<string> GetEnrolledSubjects() =>
        EnrollmentStatus == Irregular
            ? AllSubjects.Where(s => SelectedSubjects?.Contains(s) == true).ToList()
            : AllSubjects;

    /// <summary>The officer position to save, or null for a Student (ignores any stale value from a hidden field).</summary>
    public string? GetOfficerPosition() => IsOfficer ? OfficerPosition : null;
}

/// <summary>Irregular students must tick at least one known subject.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class RequiredSubjectsWhenIrregularAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var model = (RegisterViewModel)validationContext.ObjectInstance;
        if (model.EnrollmentStatus != RegisterViewModel.Irregular)
            return ValidationResult.Success;

        var picked = (value as IEnumerable<string>)?.Where(s => !string.IsNullOrWhiteSpace(s)).ToList() ?? [];
        if (picked.Count == 0)
            return new ValidationResult("Select at least one enrolled subject.");
        if (picked.Any(s => !RegisterViewModel.AllSubjects.Contains(s)))
            return new ValidationResult("One or more selected subjects are not valid.");

        return ValidationResult.Success;
    }
}

/// <summary>Class Officers must choose one of the listed positions.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class RequiredPositionWhenOfficerAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var model = (RegisterViewModel)validationContext.ObjectInstance;
        if (!model.IsOfficer)
            return ValidationResult.Success;

        if (value is not string position || string.IsNullOrWhiteSpace(position))
            return new ValidationResult("Select your officer position.");
        if (!RegisterViewModel.OfficerPositions.Contains(position))
            return new ValidationResult("Select a valid officer position.");

        return ValidationResult.Success;
    }
}

/// <summary>
/// The same four rules as the page's "Password Requirements" panel; "Passwords match" is enforced by [Compare].
/// ASCII definitions match the page script exactly, so client and server never disagree.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class PasswordRulesAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not string password || password.Length == 0)
            return ValidationResult.Success; // [Required] reports an empty password

        var missing = new List<string>();
        if (password.Length < 8) missing.Add("at least 8 characters");
        if (!password.Any(char.IsAsciiLetterUpper)) missing.Add("an uppercase letter");
        if (!password.Any(char.IsAsciiLetterLower)) missing.Add("a lowercase letter");
        if (!password.Any(c => !char.IsAsciiLetter(c))) missing.Add("a number or symbol");

        return missing.Count == 0
            ? ValidationResult.Success
            : new ValidationResult("Password needs " + string.Join(", ", missing) + ".");
    }
}