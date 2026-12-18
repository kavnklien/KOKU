using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ANQS.COMP019.Web.Models.Entities
{
    public class Subject
    {
        [Key]
        [MaxLength(20)]
        public string CourseCode { get; set; } = string.Empty;

        [Required]
        [MaxLength(150)]
        public string CourseTitle { get; set; } = string.Empty;

        [MaxLength(120)]
        public string? InstructorName { get; set; }

        public int? CourseFolderId { get; set; }

        [ForeignKey(nameof(CourseFolderId))]
        public CourseFolder? CourseFolder { get; set; }

        public bool IsArchived { get; set; } = false;

        public DateTimeOffset? ArchivedAt { get; set; }
    }
}