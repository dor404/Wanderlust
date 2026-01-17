using System.ComponentModel.DataAnnotations;

namespace TravelAgency.Web.Models;

public enum WaitingListStatus
{
    Waiting,
    Invited,
    Expired,
    Booked,
    Cancelled
}

public class WaitingListEntry
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public int PackageDepartureOptionId { get; set; }

    public int Position { get; set; }

    public WaitingListStatus Status { get; set; } = WaitingListStatus.Waiting;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? InvitedAt { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public DateTime? BookedAt { get; set; }

    // Navigation properties
    public virtual ApplicationUser User { get; set; } = null!;
    public virtual PackageDepartureOption DepartureOption { get; set; } = null!;

    // Computed properties
    public bool IsExpired => ExpiresAt.HasValue && DateTime.UtcNow > ExpiresAt.Value;

    public bool CanBook => Status == WaitingListStatus.Invited && !IsExpired;

    public TimeSpan? TimeRemaining => ExpiresAt.HasValue ? ExpiresAt.Value - DateTime.UtcNow : null;
}
