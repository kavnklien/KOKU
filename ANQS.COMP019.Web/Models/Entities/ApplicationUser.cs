using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace ANQS.COMP019.Web.Models.Entities
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [MaxLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string StudentID { get; set; } = string.Empty;

        public bool IsApproved { get; set; } = false;

        public bool MustChangePassword { get; set; } = false;

        [Required]
        [MaxLength(20)]
        public string AccountStatus { get; set; } = "ACTIVE";

        [Required]
        [MaxLength(20)]
        public string EnrollmentStatus { get; set; } = "Regular";

        [MaxLength(50)]
        public string? OfficerPosition { get; set; }

        [MaxLength(32)]
        public string? PendingStudentNumber { get; set; }

        public DateTimeOffset? PendingStudentNumberRequestedAt { get; set; }

        public string? PendingPasswordHash { get; set; }

        public DateTimeOffset? PendingPasswordRequestedAt { get; set; }

        public DateTimeOffset? LastLoginAt { get; set; }

        public int LoginCount { get; set; }
    }
}