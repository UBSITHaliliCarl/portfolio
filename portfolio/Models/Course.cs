
using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

public class Course
{
    public long CourseId { get; set; }

    [Required(ErrorMessage = "Course code is required.")]
    [StringLength(20, ErrorMessage = "Course code must be 20 characters or fewer.")]
    [RegularExpression(@"^[A-Z]{2,6}[0-9]{1,4}[A-Z0-9-]*$", ErrorMessage = "Use format like DBMWEB1 or CS101.")]
    [Display(Name = "Course Code")]
    public string CourseCode { get; set; } = "";

    [Required(ErrorMessage = "Course title is required.")]
    [StringLength(120, ErrorMessage = "Course title must be 120 characters or fewer.")]
    [Display(Name = "Course Title")]
    public string CourseTitle { get; set; } = "";

    [Required(ErrorMessage = "Term taken is required.")]
    [StringLength(30, ErrorMessage = "Term taken must be 30 characters or fewer.")]
    [Display(Name = "Term Taken")]
    public string TermTaken { get; set; } = "";

    [Required(ErrorMessage = "Units are required.")]
    [Range(0.5, 12.0, ErrorMessage = "Units must be between 0.5 and 12.0.")]
    [Display(Name = "Units")]
    public decimal Units { get; set; } = 3.0m;

    [StringLength(500, ErrorMessage = "Description must be 500 characters or fewer.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    // Populated for viewer/editor summaries
    public List<Project> Projects { get; set; } = new();
}