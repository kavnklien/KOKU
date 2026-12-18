using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ANQS.COMP019.Web.Models.Entities
{
    public class StudentSubject
    {
        [Key]
        public int StudentSubjectID { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string CourseCode { get; set; } = string.Empty;

        [ForeignKey(nameof(UserId))]
        public ApplicationUser User { get; set; } = null!;

        [ForeignKey(nameof(CourseCode))]
        public Subject Subject { get; set; } = null!;
    }
}