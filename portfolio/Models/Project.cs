using Npgsql;
using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

public class Project
{
    public long ProjectId { get; set; }

    [Required(ErrorMessage = "Please select a course.")]
    [Range(1, long.MaxValue, ErrorMessage = "Please select a valid course.")]
    [Display(Name = "Course")]
    public long CourseId { get; set; }

    public string? CourseCode { get; set; }
    public string? CourseTitle { get; set; }

    [Required(ErrorMessage = "Project title is required.")]
    [StringLength(140, ErrorMessage = "Project title must be 140 characters or fewer.")]
    [Display(Name = "Project Title")]
    public string ProjectTitle { get; set; } = "";

    [Required(ErrorMessage = "Summary is required.")]
    [StringLength(600, ErrorMessage = "Summary must be 600 characters or fewer.")]
    [Display(Name = "Summary")]
    public string Summary { get; set; } = "";

    [StringLength(300, ErrorMessage = "Repository URL must be 300 characters or fewer.")]
    [RegularExpression(@"^https?://[^\s]+$", ErrorMessage = "Repository URL must be a valid http(s) URL.")]
    [Display(Name = "Repository URL")]
    public string? RepoUrl { get; set; }

    [StringLength(300, ErrorMessage = "Video URL must be 300 characters or fewer.")]
    [RegularExpression(@"^(https?://(www\.)?(youtube\.com/(watch\?v=|shorts/)|youtu\.be/)[A-Za-z0-9_-]{11}([?&].*)?)?$",
        ErrorMessage = "Video URL must be a valid YouTube watch, youtu.be, or shorts link.")]
    [Display(Name = "YouTube Video URL")]
    public string? VideoUrl { get; set; }

    public DateOnly CreatedAt { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    // Multi-line image URLs input on create/edit forms (one URL per line)
    [Display(Name = "Image URLs (one per line)")]
    public string? ImageUrlsText { get; set; }

    public List<ProjectImage> Images { get; set; } = new();
}
