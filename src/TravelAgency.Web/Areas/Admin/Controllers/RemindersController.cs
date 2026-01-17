using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TravelAgency.Web.Data;
using TravelAgency.Web.Models;
using TravelAgency.Web.Services;

namespace TravelAgency.Web.Areas.Admin.Controllers;

public class RemindersController : AdminBaseController
{
    private readonly ApplicationDbContext _context;
    private readonly IEmailService _emailService;
    private readonly IWaitingListService _waitingListService;
    private readonly IBookingService _bookingService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<RemindersController> _logger;

    public RemindersController(
        ApplicationDbContext context,
        IEmailService emailService,
        IWaitingListService waitingListService,
        IBookingService bookingService,
        IConfiguration configuration,
        ILogger<RemindersController> logger)
    {
        _context = context;
        _emailService = emailService;
        _waitingListService = waitingListService;
        _bookingService = bookingService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var reminderDays = _configuration.GetValue<int>("BusinessRules:ReminderDaysBeforeDeparture", 5);
        var reminderDate = DateTime.UtcNow.AddDays(reminderDays);

        var upcomingDepartures = await _context.Bookings
            .Include(b => b.User)
            .Include(b => b.DepartureOption)
            .ThenInclude(d => d.TravelPackage)
            .Where(b => b.Status == BookingStatus.Confirmed &&
                b.DepartureOption.StartDate >= DateTime.UtcNow &&
                b.DepartureOption.StartDate <= reminderDate)
            .OrderBy(b => b.DepartureOption.StartDate)
            .ToListAsync();

        var expiredWaitingList = await _context.WaitingListEntries
            .Include(w => w.User)
            .Include(w => w.DepartureOption)
            .ThenInclude(d => d.TravelPackage)
            .Where(w => w.Status == WaitingListStatus.Invited && w.ExpiresAt <= DateTime.UtcNow)
            .ToListAsync();

        ViewBag.ReminderDays = reminderDays;
        ViewBag.UpcomingDepartures = upcomingDepartures;
        ViewBag.ExpiredWaitingList = expiredWaitingList;

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendDepartureReminders()
    {
        var reminderDays = _configuration.GetValue<int>("BusinessRules:ReminderDaysBeforeDeparture", 5);
        var targetDate = DateTime.UtcNow.Date.AddDays(reminderDays);

        var bookingsToRemind = await _context.Bookings
            .Include(b => b.User)
            .Include(b => b.DepartureOption)
            .ThenInclude(d => d.TravelPackage)
            .Where(b => b.Status == BookingStatus.Confirmed &&
                b.DepartureOption.StartDate.Date == targetDate)
            .ToListAsync();

        var sentCount = 0;
        foreach (var booking in bookingsToRemind)
        {
            await _emailService.SendDepartureReminderAsync(booking);
            sentCount++;
        }

        TempData["Success"] = $"Sent {sentCount} departure reminder(s).";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProcessExpiredWaitingList()
    {
        await _waitingListService.ExpireOldInvitationsAsync();
        TempData["Success"] = "Expired waiting list invitations have been processed.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReleaseExpiredBookings()
    {
        await _bookingService.ReleaseExpiredPendingBookingsAsync();
        TempData["Success"] = "Expired pending bookings have been released.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendReminderToBooking(int bookingId)
    {
        var booking = await _context.Bookings
            .Include(b => b.User)
            .Include(b => b.DepartureOption)
            .ThenInclude(d => d.TravelPackage)
            .FirstOrDefaultAsync(b => b.Id == bookingId);

        if (booking == null)
        {
            return NotFound();
        }

        await _emailService.SendDepartureReminderAsync(booking);
        TempData["Success"] = $"Reminder sent to {booking.User.Email}.";
        return RedirectToAction(nameof(Index));
    }
}
