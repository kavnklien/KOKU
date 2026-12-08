
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ANQS.COMP019.Web.Models.Enums;

namespace ANQS.COMP019.Web.Models.Entities
{
    public class ToDo
    {
        [Key]
        public int ToDoID { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public int? CalendarID { get; set; }

        [MaxLength(200)]
        public string? CustomTitle { get; set; }

        public ToDoStatus Status { get; set; }
            = ToDoStatus.Pending;

        [ForeignKey(nameof(UserId))]
        public ApplicationUser User { get; set; } = null!;

        [ForeignKey(nameof(CalendarID))]
        public Calendar? Calendar { get; set; }
    }
}
