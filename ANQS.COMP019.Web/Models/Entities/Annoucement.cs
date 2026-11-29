using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ANQS.COMP019.Web.Models.Enums;

namespace ANQS.COMP019.Web.Models.Entities
{
    public class Announcement
    {
        [Key]
        public int AnnouncementID { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string CourseCode { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Body { get; set; } = string.Empty;

        public bool IsPinned { get; set; } = false;

        public UrgencyLevel UrgencyLevel { get; set; }
            = UrgencyLevel.Normal;

        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; }
            = DateTime.UtcNow;

        [MaxLength(255)]
        public string? Link { get; set; }

        public DateTime? AnnouncementExpiration { get; set; }

        [ForeignKey(nameof(UserId))]
        public ApplicationUser User { get; set; } = null!;

        [ForeignKey(nameof(CourseCode))]
        public Subject Subject { get; set; } = null!;
    }
}