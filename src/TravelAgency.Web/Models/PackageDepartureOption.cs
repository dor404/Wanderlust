using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TravelAgency.Web.Models;

public class PackageDepartureOption
{
    public int Id { get; set; }

    public int TravelPackageId { get; set; }

    [Required]
    public DateTime StartDate { get; set; }

    [Required]
    public DateTime EndDate { get; set; }

    public int TotalRooms { get; set; }

    public int AvailableRooms { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? PriceOverride { get; set; }

    public DateTime LatestBookingDate { get; set; }

    public int CancellationDaysBeforeDeparture { get; set; } = 14;

    public bool IsActive { get; set; } = true;

    // Waiting list reservation - when a room opens up, it's reserved for the invited user
    public string? ReservedForUserId { get; set; }
    public DateTime? ReservedUntil { get; set; }

    [Timestamp]
    public byte[]? RowVersion { get; set; }

    // Navigation properties
    public virtual TravelPackage TravelPackage { get; set; } = null!;
    public virtual ApplicationUser? ReservedForUser { get; set; }
    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public virtual ICollection<WaitingListEntry> WaitingListEntries { get; set; } = new List<WaitingListEntry>();

    // Computed properties
    [NotMapped]
    public int Duration => (EndDate - StartDate).Days;

    [NotMapped]
    public bool IsSoldOut => AvailableRooms <= 0;

    [NotMapped]
    public bool HasActiveReservation => !string.IsNullOrEmpty(ReservedForUserId) && 
        ReservedUntil.HasValue && ReservedUntil.Value > DateTime.UtcNow;

    [NotMapped]
    public bool IsBookable => IsActive && AvailableRooms > 0 && DateTime.UtcNow <= LatestBookingDate && StartDate > DateTime.UtcNow;

    // Check if a specific user can book (considering reservations)
    public bool CanUserBook(string? userId)
    {
        if (!IsBookable) return false;
        
        // If there's an active reservation, only the reserved user can book
        if (HasActiveReservation)
        {
            return userId == ReservedForUserId;
        }
        
        return true;
    }

    [NotMapped]
    public decimal EffectivePrice => PriceOverride ?? TravelPackage?.CurrentPrice ?? 0;

    [NotMapped]
    public DateTime CancellationDeadline => StartDate.AddDays(-CancellationDaysBeforeDeparture);
}
