using System.ComponentModel.DataAnnotations;

namespace ANQS.COMP019.Web.Models;

/// <summary>
/// View model for voluntary password changes and forced temporary-password resets.
/// </summary>
public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Enter your current password.")]
    [DataType(DataType.Password)]
    [Display(Name = "Current Password")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a new password.")]
    [StringLength(100, ErrorMessage = "Password must be 100 characters or fewer.")]
    [PasswordRules]
    [DataType(DataType.Password)]
    [Display(Name = "New Password")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirm your new password.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
    [Display(Name = "Confirm New Password")]
    public string ConfirmNewPassword { get; set; } = string.Empty;

    public bool IsForced { get; set; }
}
