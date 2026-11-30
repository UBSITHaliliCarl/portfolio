using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

public class ProjectImage
{
    public long ImageId { get; set; }
    public long ProjectId { get; set; }

    [Required(ErrorMessage = "Image URL is required.")]
    [StringLength(400, ErrorMessage = "Image URL must be 400 characters or fewer.")]
    [RegularExpression(@"^https?://[^\s]+$", ErrorMessage = "Image URL must start with http:// or https:// and contain no spaces.")]
    [Display(Name = "Image URL")]
    public string ImageUrl { get; set; } = "";

    [StringLength(160, ErrorMessage = "Caption must be 160 characters or fewer.")]
    [Display(Name = "Caption")]
    public string? Caption { get; set; }
}