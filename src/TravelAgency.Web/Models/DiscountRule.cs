using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TravelAgency.Web.Models;

public class DiscountRule
{
    public int Id { get; set; }

    public int TravelPackageId { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Column(TypeName = "decimal(5,2)")]
    [Range(0, 100)]
    public decimal DiscountPercent { get; set; }

    [Required]
    public DateTime StartDate { get; set; }

    [Required]
    public DateTime EndDate { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public virtual TravelPackage TravelPackage { get; set; } = null!;

    // Validation: max 7 days duration
    [NotMapped]
    public bool IsValidDuration => (EndDate - StartDate).TotalDays <= 7;

    [NotMapped]
    public bool IsCurrentlyActive => IsActive && StartDate <= DateTime.UtcNow && EndDate >= DateTime.UtcNow;
}
