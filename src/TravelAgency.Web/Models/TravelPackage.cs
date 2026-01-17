using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TravelAgency.Web.Models;

public enum PackageType
{
    Family,
    Honeymoon,
    Adventure,
    Cruise,
    Luxury,
    Budget,
    Cultural,
    Beach,
    Safari,
    Ski
}

public class TravelPackage
{
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string Destination { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Country { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal BasePrice { get; set; }

    public PackageType PackageType { get; set; }

    public int? MinimumAge { get; set; }

    public int? MaximumAge { get; set; }

    public bool IsVisible { get; set; } = true;

    public int Popularity { get; set; } = 0;

    [StringLength(500)]
    public string? ImageUrl { get; set; }

    [StringLength(500)]
    public string? ImageUrl2 { get; set; }

    [StringLength(500)]
    public string? ImageUrl3 { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [Timestamp]
    public byte[]? RowVersion { get; set; }

    // Navigation properties
    public virtual ICollection<PackageDepartureOption> DepartureOptions { get; set; } = new List<PackageDepartureOption>();
    public virtual ICollection<DiscountRule> DiscountRules { get; set; } = new List<DiscountRule>();
    public virtual ICollection<TripReview> Reviews { get; set; } = new List<TripReview>();

    // Computed properties
    [NotMapped]
    public decimal CurrentPrice
    {
        get
        {
            var activeDiscount = DiscountRules
                .Where(d => d.IsActive && d.StartDate <= DateTime.UtcNow && d.EndDate >= DateTime.UtcNow)
                .OrderByDescending(d => d.DiscountPercent)
                .FirstOrDefault();

            if (activeDiscount != null)
            {
                return BasePrice * (1 - activeDiscount.DiscountPercent / 100m);
            }
            return BasePrice;
        }
    }

    [NotMapped]
    public bool IsOnSale => DiscountRules.Any(d => d.IsActive && d.StartDate <= DateTime.UtcNow && d.EndDate >= DateTime.UtcNow);

    [NotMapped]
    public decimal? DiscountPercentage => DiscountRules
        .Where(d => d.IsActive && d.StartDate <= DateTime.UtcNow && d.EndDate >= DateTime.UtcNow)
        .OrderByDescending(d => d.DiscountPercent)
        .FirstOrDefault()?.DiscountPercent;

    [NotMapped]
    public string AgeRestriction
    {
        get
        {
            if (MinimumAge.HasValue && MaximumAge.HasValue)
                return $"{MinimumAge}-{MaximumAge} years";
            if (MinimumAge.HasValue)
                return $"{MinimumAge}+ years";
            if (MaximumAge.HasValue)
                return $"Up to {MaximumAge} years";
            return "All ages";
        }
    }
}
