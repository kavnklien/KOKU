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

public class PersonalTaskInputModel
{
    [Required(ErrorMessage = "Title is required.")]
    [MaxLength(120, ErrorMessage = "Title must be 120 characters or fewer.")]
    public string Title { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? CourseCode { get; set; }

    public DateTimeOffset? DueAt { get; set; }

    [MaxLength(500, ErrorMessage = "Notes must be 500 characters or fewer.")]
    public string? Notes { get; set; }
}