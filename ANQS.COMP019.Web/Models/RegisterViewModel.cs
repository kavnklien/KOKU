using System.ComponentModel.DataAnnotations;

namespace ANQS.COMP019.Web.Models;

public class RegisterViewModel
{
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
    // Expected format: YYYY-NNNNN-XX-N (adjust the pattern if your PUP numbers differ).
    [Required(ErrorMessage = "Enter your Student Number.")]
    [RegularExpression(@"^\d{4}-\d{5}-[A-Z]{2}-\d$", ErrorMessage = "Use the format 0000-00000-MN-0.")]
    [Display(Name = "Student Number")]
    public string StudentNumber { get => _studentNumber; set => _studentNumber = value?.Trim().ToUpperInvariant() ?? string.Empty; }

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
