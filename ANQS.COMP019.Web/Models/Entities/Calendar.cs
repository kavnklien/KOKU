
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ANQS.COMP019.Web.Models.Entities
{
    public class Calendar
    {
        [Key]
        public int CalendarID { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? CourseCode { get; set; }

        public int? AnnouncementID { get; set; }

        public DateTime? Deadline { get; set; }

        public DateTime? StartTime { get; set; }

        public DateTime? EndTime { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        public string? Body { get; set; }

        [MaxLength(255)]
        public string? Link { get; set; }

        [ForeignKey(nameof(UserId))]
        public ApplicationUser User { get; set; } = null!;

        [ForeignKey(nameof(CourseCode))]
        public Subject? Subject { get; set; }

        [ForeignKey(nameof(AnnouncementID))]
        public Announcement? Announcement { get; set; }

        public bool IsArchived { get; set; } = false;

        public DateTime? ArchivedAt { get; set; }
    }
}
