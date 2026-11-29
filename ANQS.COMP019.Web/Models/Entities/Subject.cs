using System.ComponentModel.DataAnnotations;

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
    }
}