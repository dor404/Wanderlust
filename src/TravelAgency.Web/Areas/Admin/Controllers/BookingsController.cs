using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TravelAgency.Web.Data;
using TravelAgency.Web.Models;
using TravelAgency.Web.Services;

namespace TravelAgency.Web.Areas.Admin.Controllers;

public class BookingsController : AdminBaseController
{
    private readonly ApplicationDbContext _context;
    private readonly IBookingService _bookingService;
    private readonly ILogger<BookingsController> _logger;

    public BookingsController(
        ApplicationDbContext context,
        IBookingService bookingService,
        ILogger<BookingsController> logger)
    {
        _context = context;
        _bookingService = bookingService;
        _logger = logger;
    }

    public async Task<IActionResult> Index(BookingStatus? status = null, string? search = null)
    {
        var query = _context.Bookings
            .Include(b => b.User)
            .Include(b => b.DepartureOption)
            .ThenInclude(d => d.TravelPackage)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(b => b.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchLower = search.ToLower();
            query = query.Where(b =>
                b.User.Email!.ToLower().Contains(searchLower) ||
                b.User.FirstName.ToLower().Contains(searchLower) ||
                b.User.LastName.ToLower().Contains(searchLower) ||
                b.DepartureOption.TravelPackage.Name.ToLower().Contains(searchLower));
        }

        var bookings = await query
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        ViewBag.CurrentStatus = status;
        ViewBag.CurrentSearch = search;

        return View(bookings);
    }

    public async Task<IActionResult> Details(int id)
    {
        var booking = await _context.Bookings
            .Include(b => b.User)
            .Include(b => b.DepartureOption)
            .ThenInclude(d => d.TravelPackage)
            .Include(b => b.PaymentAttempts)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (booking == null)
        {
            return NotFound();
        }

        return View(booking);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelBooking(int id, string? reason)
    {
        var booking = await _context.Bookings
            .Include(b => b.DepartureOption)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (booking == null)
        {
            return NotFound();
        }

        var (success, message, _) = await _bookingService.CancelBookingAsync(id, booking.UserId, reason ?? "Cancelled by admin");

        if (success)
        {
            TempData["Success"] = message;
        }
        else
        {
            TempData["Error"] = message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReleaseExpiredBookings()
    {
        await _bookingService.ReleaseExpiredPendingBookingsAsync();
        TempData["Success"] = "Expired pending bookings have been released.";
        return RedirectToAction(nameof(Index));
    }
}
