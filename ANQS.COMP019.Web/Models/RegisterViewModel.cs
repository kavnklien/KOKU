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

    /// <summary>Course codes ticked on the form. Only required (and only used) when EnrollmentStatus is Irregular.</summary>
    [RequiredSubjectsWhenIrregular]
    [Display(Name = "Enrolled subjects")]
    public List<string> SelectedSubjects { get; set; } = new();

    // Mirrors the 5-rule Identity policy in Program.cs and ChangePasswordViewModel:
    // 8+ characters, 1 uppercase, 1 lowercase, 1 number, and 1 special character.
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

/// <summary>
/// Matches the 5-rule Identity password policy in Program.cs and ChangePasswordViewModel;
/// "Passwords match" is enforced by [Compare].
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
        if (!password.Any(char.IsAsciiDigit)) missing.Add("a number");
        if (!password.Any(c => !char.IsAsciiLetterOrDigit(c) && !char.IsWhiteSpace(c))) missing.Add("a special character");

        return missing.Count == 0
            ? ValidationResult.Success
            : new ValidationResult("Password needs " + string.Join(", ", missing) + ".");
    }
}