using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TravelAgency.Web.Models;
using TravelAgency.Web.Models.ViewModels;
using TravelAgency.Web.Services;

namespace TravelAgency.Web.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IBookingService _bookingService;
    private readonly IWaitingListService _waitingListService;
    private readonly IPdfService _pdfService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(
        UserManager<ApplicationUser> userManager,
        IBookingService bookingService,
        IWaitingListService waitingListService,
        IPdfService pdfService,
        IConfiguration configuration,
        ILogger<DashboardController> logger)
    {
        _userManager = userManager;
        _bookingService = bookingService;
        _waitingListService = waitingListService;
        _pdfService = pdfService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }

        var bookings = await _bookingService.GetUserBookingsAsync(user.Id);
        var waitingListEntries = await _waitingListService.GetUserWaitingListEntriesAsync(user.Id);
        var maxBookings = _configuration.GetValue<int>("BusinessRules:MaxActiveBookingsPerUser", 3);

        var upcomingBookings = bookings
            .Where(b => b.Status == BookingStatus.Confirmed && b.DepartureOption.StartDate > DateTime.UtcNow)
            .OrderBy(b => b.DepartureOption.StartDate)
            .Select(MapToBookingDetails)
            .ToList();

        var pastBookings = bookings
            .Where(b => (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Completed) 
                && b.DepartureOption.EndDate < DateTime.UtcNow)
            .OrderByDescending(b => b.DepartureOption.EndDate)
            .Select(MapToBookingDetails)
            .ToList();

        var pendingBookings = bookings
            .Where(b => b.Status == BookingStatus.PendingPayment)
            .OrderBy(b => b.CreatedAt)
            .Select(MapToBookingDetails)
            .ToList();

        var waitingListViewModels = new List<WaitingListViewModel>();
        foreach (var entry in waitingListEntries)
        {
            var totalWaiting = await _waitingListService.GetWaitingCountAsync(entry.PackageDepartureOptionId);
            var estimatedTime = await _waitingListService.GetEstimatedWaitTimeAsync(
                entry.PackageDepartureOptionId, entry.Position);

            waitingListViewModels.Add(new WaitingListViewModel
            {
                Id = entry.Id,
                PackageName = entry.DepartureOption.TravelPackage.Name,
                Destination = entry.DepartureOption.TravelPackage.Destination,
                StartDate = entry.DepartureOption.StartDate,
                EndDate = entry.DepartureOption.EndDate,
                Position = entry.Position,
                Status = entry.Status,
                ExpiresAt = entry.ExpiresAt,
                CanBook = entry.CanBook,
                TotalWaiting = totalWaiting,
                EstimatedWaitTime = estimatedTime
            });
        }

        var viewModel = new UserDashboardViewModel
        {
            UserName = user.FullName,
            Email = user.Email ?? "",
            UpcomingBookings = upcomingBookings,
            PastBookings = pastBookings,
            PendingBookings = pendingBookings,
            WaitingListEntries = waitingListViewModels,
            ActiveBookingsCount = await _bookingService.GetActiveBookingsCountAsync(user.Id),
            MaxAllowedBookings = maxBookings
        };

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> DownloadItinerary(int bookingId)
    {
        var userId = _userManager.GetUserId(User);
        var booking = await _bookingService.GetBookingWithDetailsAsync(bookingId);

        if (booking == null || booking.UserId != userId)
        {
            return NotFound();
        }

        if (booking.Status != BookingStatus.Confirmed && booking.Status != BookingStatus.Completed)
        {
            TempData["Error"] = "Itinerary is only available for confirmed bookings.";
            return RedirectToAction("Index");
        }

        var pdfBytes = await _pdfService.GenerateItineraryAsync(booking);
        var fileName = $"Itinerary_{booking.DepartureOption.TravelPackage.Destination}_{booking.Id}.pdf";

        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet]
    public async Task<IActionResult> Countdown(int bookingId)
    {
        var userId = _userManager.GetUserId(User);
        var booking = await _bookingService.GetBookingWithDetailsAsync(bookingId);

        if (booking == null || booking.UserId != userId)
        {
            return NotFound();
        }

        var timeUntilDeparture = booking.DepartureOption.StartDate - DateTime.UtcNow;

        var viewModel = new BookingCountdownViewModel
        {
            BookingId = booking.Id,
            PackageName = booking.DepartureOption.TravelPackage.Name,
            Destination = booking.DepartureOption.TravelPackage.Destination,
            DepartureDate = booking.DepartureOption.StartDate,
            DaysRemaining = (int)timeUntilDeparture.TotalDays,
            HoursRemaining = timeUntilDeparture.Hours,
            MinutesRemaining = timeUntilDeparture.Minutes
        };

        return Json(viewModel);
    }

    private BookingDetailsViewModel MapToBookingDetails(Booking booking)
    {
        return new BookingDetailsViewModel
        {
            Id = booking.Id,
            PackageName = booking.DepartureOption.TravelPackage.Name,
            Destination = booking.DepartureOption.TravelPackage.Destination,
            Country = booking.DepartureOption.TravelPackage.Country,
            ImageUrl = booking.DepartureOption.TravelPackage.ImageUrl,
            StartDate = booking.DepartureOption.StartDate,
            EndDate = booking.DepartureOption.EndDate,
            Duration = booking.DepartureOption.Duration,
            RoomsBooked = booking.RoomsBooked,
            NumberOfGuests = booking.NumberOfGuests,
            TotalPrice = booking.TotalPrice,
            PricePaid = booking.PricePaid,
            Status = booking.Status,
            CreatedAt = booking.CreatedAt,
            ConfirmedAt = booking.ConfirmedAt,
            SpecialRequests = booking.SpecialRequests,
            DaysUntilDeparture = booking.DaysUntilDeparture,
            CanBeCancelled = booking.CanBeCancelled,
            CancellationDeadline = booking.DepartureOption.CancellationDeadline,
            IsUpcoming = booking.IsUpcoming,
            IsPast = booking.IsPast,
            PackageId = booking.DepartureOption.TravelPackageId
        };
    }
}
