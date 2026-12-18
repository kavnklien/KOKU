using System.ComponentModel.DataAnnotations;

namespace ANQS.COMP019.Web.Models;

public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Enter your current password.")]
    [DataType(DataType.Password)]
    [Display(Name = "Current Password")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a new password.")]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
    [StringLength(100, ErrorMessage = "Password must be 100 characters or fewer.")]
    [DataType(DataType.Password)]
    [Display(Name = "New Password")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirm your new password.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm New Password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    /// <summary>
    /// True when the user was redirected here after an Admin temporary password reset.
    /// </summary>
    public bool IsForcedReset { get; set; }

    /// <summary>
    /// True for non-Admin voluntary password changes, which queue for Class President approval.
    /// </summary>
    public bool RequiresAdminApproval { get; set; }

    /// <summary>
    /// True when a hashed password change request is currently awaiting Class President approval.
    /// </summary>
    public bool HasPendingPasswordRequest { get; set; }

    /// <summary>
    /// Manila-formatted timestamp of the pending password change request (never contains a password or hash).
    /// </summary>
    public string? PendingPasswordRequestedAtDisplay { get; set; }
}
