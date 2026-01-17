namespace TravelAgency.Web.Models.ViewModels;

public class UserDashboardViewModel
{
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public IEnumerable<BookingDetailsViewModel> UpcomingBookings { get; set; } = new List<BookingDetailsViewModel>();
    public IEnumerable<BookingDetailsViewModel> PastBookings { get; set; } = new List<BookingDetailsViewModel>();
    public IEnumerable<BookingDetailsViewModel> PendingBookings { get; set; } = new List<BookingDetailsViewModel>();
    public IEnumerable<WaitingListViewModel> WaitingListEntries { get; set; } = new List<WaitingListViewModel>();
    public int ActiveBookingsCount { get; set; }
    public int MaxAllowedBookings { get; set; } = 3;
    public bool ShowPastTrips { get; set; } = true;
}

public class BookingCountdownViewModel
{
    public int BookingId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public DateTime DepartureDate { get; set; }
    public int DaysRemaining { get; set; }
    public int HoursRemaining { get; set; }
    public int MinutesRemaining { get; set; }
}

public class CancelBookingViewModel
{
    public int BookingId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public decimal RefundAmount { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime CancellationDeadline { get; set; }
}
