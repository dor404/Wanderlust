using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TravelAgency.Web.Models;

public enum BookingStatus
{
    PendingPayment,
    Confirmed,
    Cancelled,
    Completed
}

public class Booking
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public int PackageDepartureOptionId { get; set; }

    public int RoomsBooked { get; set; } = 1;

    public int NumberOfGuests { get; set; } = 1;

    public BookingStatus Status { get; set; } = BookingStatus.PendingPayment;

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalPrice { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal PricePaid { get; set; }

    public string? SpecialRequests { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ConfirmedAt { get; set; }

    public DateTime? CancelledAt { get; set; }

    public string? CancellationReason { get; set; }

    [StringLength(100)]
    public string? ClientFingerprint { get; set; }

    [Timestamp]
    public byte[]? RowVersion { get; set; }

    // Navigation properties
    public virtual ApplicationUser User { get; set; } = null!;
    public virtual PackageDepartureOption DepartureOption { get; set; } = null!;
    public virtual ICollection<PaymentAttempt> PaymentAttempts { get; set; } = new List<PaymentAttempt>();

    // Computed properties
    [NotMapped]
    public bool IsActive => Status == BookingStatus.PendingPayment || Status == BookingStatus.Confirmed;

    [NotMapped]
    public bool CanBeCancelled => Status == BookingStatus.Confirmed && 
        DepartureOption != null && 
        DateTime.UtcNow < DepartureOption.CancellationDeadline;

    [NotMapped]
    public int DaysUntilDeparture => DepartureOption != null 
        ? (DepartureOption.StartDate - DateTime.UtcNow).Days 
        : 0;

    [NotMapped]
    public bool IsUpcoming => Status == BookingStatus.Confirmed && 
        DepartureOption != null && 
        DepartureOption.StartDate > DateTime.UtcNow;

    [NotMapped]
    public bool IsPast => DepartureOption != null && DepartureOption.EndDate < DateTime.UtcNow;
}
