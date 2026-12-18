using System.ComponentModel.DataAnnotations;

namespace ANQS.COMP019.Web.Models.Entities
{
    public class CourseFolder
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(40)]
        public string SectionName { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string AcademicYear { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string Semester { get; set; } = string.Empty;

        [Required]
        [MaxLength(64)]
        public string ShareToken { get; set; } = string.Empty;

        public bool IsShareLinkEnabled { get; set; } = true;

        public bool IsArchived { get; set; } = false;

        public DateTimeOffset? ArchivedAt { get; set; }

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

        public ICollection<Subject> Subjects { get; set; } = new List<Subject>();
    }
}
