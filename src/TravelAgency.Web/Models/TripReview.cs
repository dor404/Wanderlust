using System.ComponentModel.DataAnnotations;

namespace TravelAgency.Web.Models;

public class TripReview
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public int TravelPackageId { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; }

    [Required]
    [StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(2000)]
    public string Content { get; set; } = string.Empty;

    public bool IsApproved { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public virtual ApplicationUser User { get; set; } = null!;
    public virtual TravelPackage TravelPackage { get; set; } = null!;
}
