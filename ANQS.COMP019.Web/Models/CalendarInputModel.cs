using System.ComponentModel.DataAnnotations;

namespace ANQS.COMP019.Web.Models;

public class CalendarInputModel
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    public string? Body { get; set; }

    [MaxLength(20)]
    public string? CourseCode { get; set; }

    public DateTimeOffset? Deadline { get; set; }

    public DateTimeOffset? StartTime { get; set; }

    public DateTimeOffset? EndTime { get; set; }

    [MaxLength(255)]
    public string? Link { get; set; }
}