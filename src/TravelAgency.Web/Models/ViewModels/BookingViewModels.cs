using System.ComponentModel.DataAnnotations;

namespace TravelAgency.Web.Models.ViewModels;

public class CreateBookingViewModel
{
    public int DepartureOptionId { get; set; }
    public PackageCardViewModel Package { get; set; } = new();
    public DepartureOptionViewModel DepartureOption { get; set; } = new();

    [Range(1, 10, ErrorMessage = "Number of rooms must be between 1 and 10")]
    public int RoomsToBook { get; set; } = 1;

    [Range(1, 50, ErrorMessage = "Number of guests must be between 1 and 50")]
    public int NumberOfGuests { get; set; } = 1;

    [StringLength(1000)]
    public string? SpecialRequests { get; set; }

    public decimal TotalPrice { get; set; }
}

public class BookingConfirmationViewModel
{
    public int BookingId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int RoomsBooked { get; set; }
    public int NumberOfGuests { get; set; }
    public decimal TotalPrice { get; set; }
    public BookingStatus Status { get; set; }
}

public class BookingDetailsViewModel
{
    public int Id { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int Duration { get; set; }
    public int RoomsBooked { get; set; }
    public int NumberOfGuests { get; set; }
    public decimal TotalPrice { get; set; }
    public decimal PricePaid { get; set; }
    public BookingStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public string? SpecialRequests { get; set; }
    public int DaysUntilDeparture { get; set; }
    public bool CanBeCancelled { get; set; }
    public DateTime CancellationDeadline { get; set; }
    public bool IsUpcoming { get; set; }
    public bool IsPast { get; set; }
    public int PackageId { get; set; }
}

public class WaitingListViewModel
{
    public int Id { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int Position { get; set; }
    public WaitingListStatus Status { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool CanBook { get; set; }
    public int TotalWaiting { get; set; }
    public string EstimatedWaitTime { get; set; } = string.Empty;
}

public class JoinWaitingListViewModel
{
    public int DepartureOptionId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int CurrentWaitingCount { get; set; }
    public string EstimatedWaitTime { get; set; } = string.Empty;
}
