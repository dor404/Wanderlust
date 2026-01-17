using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TravelAgency.Web.Data;
using TravelAgency.Web.Models;
using TravelAgency.Web.Models.ViewModels;
using TravelAgency.Web.Services;

namespace TravelAgency.Web.Controllers;

[Authorize]
public class BookingController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IBookingService _bookingService;
    private readonly IWaitingListService _waitingListService;
    private readonly ILogger<BookingController> _logger;

    public BookingController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IBookingService bookingService,
        IWaitingListService waitingListService,
        ILogger<BookingController> logger)
    {
        _context = context;
        _userManager = userManager;
        _bookingService = bookingService;
        _waitingListService = waitingListService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Create(int departureOptionId)
    {
        var userId = _userManager.GetUserId(User);
        
        // Check if user can book
        if (!await _bookingService.CanUserBookAsync(userId!))
        {
            TempData["Error"] = "You have reached the maximum of 3 active bookings. Please complete or cancel an existing booking first.";
            return RedirectToAction("Index", "Dashboard");
        }

        var departureOption = await _context.PackageDepartureOptions
            .Include(d => d.TravelPackage)
            .ThenInclude(p => p.DiscountRules)
            .FirstOrDefaultAsync(d => d.Id == departureOptionId);

        if (departureOption == null)
        {
            return NotFound();
        }

        if (!departureOption.IsBookable)
        {
            if (departureOption.IsSoldOut)
            {
                return RedirectToAction("JoinWaitingList", new { departureOptionId });
            }
            TempData["Error"] = "This departure is no longer available for booking.";
            return RedirectToAction("Details", "Packages", new { id = departureOption.TravelPackageId });
        }

        var package = departureOption.TravelPackage;
        var waitingCount = await _waitingListService.GetWaitingCountAsync(departureOptionId);

        var viewModel = new CreateBookingViewModel
        {
            DepartureOptionId = departureOptionId,
            Package = new PackageCardViewModel
            {
                Id = package.Id,
                Name = package.Name,
                Destination = package.Destination,
                Country = package.Country,
                ImageUrl = package.ImageUrl,
                BasePrice = package.BasePrice,
                CurrentPrice = package.CurrentPrice,
                IsOnSale = package.IsOnSale,
                DiscountPercentage = package.DiscountPercentage,
                PackageType = package.PackageType,
                AgeRestriction = package.AgeRestriction
            },
            DepartureOption = new DepartureOptionViewModel
            {
                Id = departureOption.Id,
                StartDate = departureOption.StartDate,
                EndDate = departureOption.EndDate,
                Duration = departureOption.Duration,
                AvailableRooms = departureOption.AvailableRooms,
                TotalRooms = departureOption.TotalRooms,
                Price = departureOption.PriceOverride ?? package.CurrentPrice,
                IsBookable = departureOption.IsBookable,
                WaitingListCount = waitingCount
            },
            RoomsToBook = 1,
            NumberOfGuests = 1,
            TotalPrice = departureOption.PriceOverride ?? package.CurrentPrice
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateBookingViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var userId = _userManager.GetUserId(User);
        var clientFingerprint = GetClientFingerprint();

        var (success, message, bookingId) = await _bookingService.CreateBookingAsync(
            userId!,
            model.DepartureOptionId,
            model.RoomsToBook,
            model.NumberOfGuests,
            model.SpecialRequests,
            clientFingerprint);

        if (!success)
        {
            if (message.StartsWith("SOLD_OUT:"))
            {
                TempData["Warning"] = message.Replace("SOLD_OUT:", "");
                return RedirectToAction("JoinWaitingList", new { departureOptionId = model.DepartureOptionId });
            }

            TempData["Error"] = message;
            return RedirectToAction("Create", new { departureOptionId = model.DepartureOptionId });
        }

        TempData["Success"] = message;
        return RedirectToAction("Payment", "Payment", new { bookingId });
    }

    [HttpGet]
    public async Task<IActionResult> JoinWaitingList(int departureOptionId)
    {
        var departureOption = await _context.PackageDepartureOptions
            .Include(d => d.TravelPackage)
            .FirstOrDefaultAsync(d => d.Id == departureOptionId);

        if (departureOption == null)
        {
            return NotFound();
        }

        var waitingCount = await _waitingListService.GetWaitingCountAsync(departureOptionId);
        var estimatedTime = await _waitingListService.GetEstimatedWaitTimeAsync(departureOptionId, waitingCount + 1);

        var viewModel = new JoinWaitingListViewModel
        {
            DepartureOptionId = departureOptionId,
            PackageName = departureOption.TravelPackage.Name,
            Destination = departureOption.TravelPackage.Destination,
            StartDate = departureOption.StartDate,
            EndDate = departureOption.EndDate,
            CurrentWaitingCount = waitingCount,
            EstimatedWaitTime = estimatedTime
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> JoinWaitingList(JoinWaitingListViewModel model)
    {
        var userId = _userManager.GetUserId(User);
        
        var (success, message, position) = await _waitingListService.JoinWaitingListAsync(userId!, model.DepartureOptionId);

        if (success)
        {
            TempData["Success"] = $"You have been added to the waiting list at position {position}. We'll notify you when a spot becomes available.";
        }
        else
        {
            TempData["Error"] = message;
        }

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LeaveWaitingList(int departureOptionId)
    {
        var userId = _userManager.GetUserId(User);
        
        var (success, message) = await _waitingListService.LeaveWaitingListAsync(userId!, departureOptionId);

        if (success)
        {
            TempData["Success"] = message;
        }
        else
        {
            TempData["Error"] = message;
        }

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet]
    public async Task<IActionResult> BookFromWaitingList(int departureOptionId)
    {
        var userId = _userManager.GetUserId(User);
        
        // Check if it's user's turn
        if (!await _waitingListService.IsUsersTurnAsync(userId!, departureOptionId))
        {
            TempData["Error"] = "It's not your turn to book yet, or your invitation has expired.";
            return RedirectToAction("Index", "Dashboard");
        }

        // Redirect to regular booking flow
        return RedirectToAction("Create", new { departureOptionId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int bookingId, string? reason)
    {
        var userId = _userManager.GetUserId(User);
        
        var (success, message, refundAmount) = await _bookingService.CancelBookingAsync(bookingId, userId!, reason);

        if (success)
        {
            TempData["Success"] = refundAmount > 0 
                ? $"{message} A refund of ${refundAmount:N2} will be processed."
                : message;
        }
        else
        {
            TempData["Error"] = message;
        }

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = _userManager.GetUserId(User);
        var booking = await _bookingService.GetBookingWithDetailsAsync(id);

        if (booking == null || booking.UserId != userId)
        {
            return NotFound();
        }

        var viewModel = new BookingDetailsViewModel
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

        return View(viewModel);
    }

    private string GetClientFingerprint()
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var userAgent = HttpContext.Request.Headers.UserAgent.ToString();
        var combined = $"{ip}|{userAgent}";
        
        using var sha = System.Security.Cryptography.SHA256.Create();
        var hash = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(combined));
        return Convert.ToBase64String(hash).Substring(0, 20);
    }
}
