using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TravelAgency.Web.Models;

public enum PaymentProvider
{
    Simulated,
    PayPal
}

public enum PaymentStatus
{
    Pending,
    Successful,
    Failed,
    Refunded
}

public class PaymentAttempt
{
    public int Id { get; set; }

    public int BookingId { get; set; }

    public PaymentProvider Provider { get; set; }

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    [StringLength(100)]
    public string? ProviderReferenceId { get; set; }

    [StringLength(500)]
    public string? ProviderResponse { get; set; }

    // Note: We NEVER store credit card numbers (PRD requirement)
    // Only store last 4 digits for display purposes
    [StringLength(4)]
    public string? CardLastFour { get; set; }

    [StringLength(50)]
    public string? CardType { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAt { get; set; }

    // Navigation properties
    public virtual Booking Booking { get; set; } = null!;
}
