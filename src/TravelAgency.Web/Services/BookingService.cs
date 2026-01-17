using Microsoft.EntityFrameworkCore;
using TravelAgency.Web.Data;
using TravelAgency.Web.Models;

namespace TravelAgency.Web.Services;

public class BookingService : IBookingService
{
    private readonly ApplicationDbContext _context;
    private readonly IWaitingListService _waitingListService;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<BookingService> _logger;

    public BookingService(
        ApplicationDbContext context,
        IWaitingListService waitingListService,
        IEmailService emailService,
        IConfiguration configuration,
        ILogger<BookingService> logger)
    {
        _context = context;
        _waitingListService = waitingListService;
        _emailService = emailService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<(bool Success, string Message, int? BookingId)> CreateBookingAsync(
        string userId,
        int departureOptionId,
        int roomsToBook,
        int numberOfGuests,
        string? specialRequests,
        string? clientFingerprint)
    {
        var maxBookings = _configuration.GetValue<int>("BusinessRules:MaxActiveBookingsPerUser", 3);

        // Check if user can book (max 3 active bookings)
        var activeCount = await GetActiveBookingsCountAsync(userId);
        if (activeCount >= maxBookings)
        {
            return (false, $"You already have {maxBookings} active bookings. Please complete or cancel one before booking another trip.", null);
        }

        // Use a transaction for concurrency control
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // Get departure option with lock
            var departureOption = await _context.PackageDepartureOptions
                .Include(d => d.TravelPackage)
                .ThenInclude(p => p.DiscountRules)
                .FirstOrDefaultAsync(d => d.Id == departureOptionId);

            if (departureOption == null)
            {
                return (false, "The selected departure option no longer exists.", null);
            }

            if (!departureOption.IsActive)
            {
                return (false, "This departure option is no longer available.", null);
            }

            if (DateTime.UtcNow > departureOption.LatestBookingDate)
            {
                return (false, "The booking deadline for this departure has passed.", null);
            }

            if (departureOption.StartDate <= DateTime.UtcNow)
            {
                return (false, "This trip has already departed.", null);
            }

            // Check for concurrent "last room" scenario from same client
            if (departureOption.AvailableRooms == roomsToBook && !string.IsNullOrEmpty(clientFingerprint))
            {
                var recentAttempt = await _context.Bookings
                    .Where(b => b.PackageDepartureOptionId == departureOptionId
                        && b.ClientFingerprint == clientFingerprint
                        && b.CreatedAt > DateTime.UtcNow.AddMinutes(-1)
                        && b.Status == BookingStatus.PendingPayment)
                    .FirstOrDefaultAsync();

                if (recentAttempt != null)
                {
                    return (false, "You already have a pending booking for this trip. Please complete your payment.", null);
                }
            }

            // Check if room is reserved for a waiting list user
            if (departureOption.HasActiveReservation && departureOption.ReservedForUserId != userId)
            {
                return (false, "SOLD_OUT:This room is currently reserved for a waiting list member. Would you like to join the waiting list?", null);
            }

            // Check availability
            if (departureOption.AvailableRooms < roomsToBook)
            {
                if (departureOption.AvailableRooms == 0)
                {
                    return (false, "SOLD_OUT:This trip is fully booked. Would you like to join the waiting list?", null);
                }
                return (false, $"Only {departureOption.AvailableRooms} room(s) available. Please reduce your selection.", null);
            }

            // Calculate price
            var pricePerRoom = departureOption.PriceOverride ?? departureOption.TravelPackage.CurrentPrice;
            var totalPrice = pricePerRoom * roomsToBook;

            // Decrement available rooms atomically
            departureOption.AvailableRooms -= roomsToBook;

            // Clear reservation if this user had one (they're now booking)
            if (departureOption.ReservedForUserId == userId)
            {
                departureOption.ReservedForUserId = null;
                departureOption.ReservedUntil = null;
                
                // Also update the waiting list entry to "Booked" status
                var waitingEntry = await _context.WaitingListEntries
                    .FirstOrDefaultAsync(w => w.UserId == userId && 
                        w.PackageDepartureOptionId == departureOptionId &&
                        w.Status == WaitingListStatus.Invited);
                if (waitingEntry != null)
                {
                    waitingEntry.Status = WaitingListStatus.Booked;
                    waitingEntry.BookedAt = DateTime.UtcNow;
                }
            }

            // Create booking
            var booking = new Booking
            {
                UserId = userId,
                PackageDepartureOptionId = departureOptionId,
                RoomsBooked = roomsToBook,
                NumberOfGuests = numberOfGuests,
                TotalPrice = totalPrice,
                SpecialRequests = specialRequests,
                ClientFingerprint = clientFingerprint,
                Status = BookingStatus.PendingPayment
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            _logger.LogInformation("Booking {BookingId} created for user {UserId}", booking.Id, userId);

            return (true, "Booking created successfully. Please complete payment within 30 minutes.", booking.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync();
            return (false, "SOLD_OUT:Another user just booked the last room. Would you like to join the waiting list?", null);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error creating booking for user {UserId}", userId);
            return (false, "An error occurred while processing your booking. Please try again.", null);
        }
    }

    public async Task<(bool Success, string Message)> ConfirmBookingAsync(int bookingId)
    {
        var booking = await _context.Bookings
            .Include(b => b.DepartureOption)
            .ThenInclude(d => d.TravelPackage)
            .Include(b => b.User)
            .FirstOrDefaultAsync(b => b.Id == bookingId);

        if (booking == null)
        {
            return (false, "Booking not found.");
        }

        if (booking.Status != BookingStatus.PendingPayment)
        {
            return (false, "This booking has already been processed.");
        }

        booking.Status = BookingStatus.Confirmed;
        booking.ConfirmedAt = DateTime.UtcNow;
        booking.PricePaid = booking.TotalPrice;

        // Increment package popularity
        booking.DepartureOption.TravelPackage.Popularity++;

        await _context.SaveChangesAsync();

        // Send confirmation email
        await _emailService.SendBookingConfirmationAsync(booking);

        _logger.LogInformation("Booking {BookingId} confirmed", bookingId);

        return (true, "Your booking has been confirmed! Check your email for details.");
    }

    public async Task<(bool Success, string Message, decimal RefundAmount)> CancelBookingAsync(
        int bookingId,
        string userId,
        string? reason)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var booking = await _context.Bookings
                .Include(b => b.DepartureOption)
                .ThenInclude(d => d.TravelPackage)
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == userId);

            if (booking == null)
            {
                return (false, "Booking not found.", 0);
            }

            if (booking.Status == BookingStatus.Cancelled)
            {
                return (false, "This booking has already been cancelled.", 0);
            }

            if (booking.Status == BookingStatus.Completed)
            {
                return (false, "Cannot cancel a completed booking.", 0);
            }

            // Check cancellation deadline
            if (booking.Status == BookingStatus.Confirmed && !booking.CanBeCancelled)
            {
                return (false, $"Cancellation deadline has passed. Bookings must be cancelled at least {booking.DepartureOption.CancellationDaysBeforeDeparture} days before departure.", 0);
            }

            var wasConfirmed = booking.Status == BookingStatus.Confirmed;
            var refundAmount = booking.PricePaid;

            // Return rooms to inventory
            booking.DepartureOption.AvailableRooms += booking.RoomsBooked;

            // Update booking status
            booking.Status = BookingStatus.Cancelled;
            booking.CancelledAt = DateTime.UtcNow;
            booking.CancellationReason = reason;

            await _context.SaveChangesAsync();

            // Notify waiting list if rooms became available
            if (wasConfirmed)
            {
                await _waitingListService.NotifyNextInLineAsync(booking.PackageDepartureOptionId);
            }

            await transaction.CommitAsync();

            // Send cancellation email
            await _emailService.SendBookingCancellationAsync(booking, refundAmount);

            _logger.LogInformation("Booking {BookingId} cancelled by user {UserId}", bookingId, userId);

            return (true, "Your booking has been cancelled successfully.", refundAmount);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error cancelling booking {BookingId}", bookingId);
            return (false, "An error occurred while cancelling your booking.", 0);
        }
    }

    public async Task<Booking?> GetBookingAsync(int bookingId)
    {
        return await _context.Bookings.FindAsync(bookingId);
    }

    public async Task<Booking?> GetBookingWithDetailsAsync(int bookingId)
    {
        return await _context.Bookings
            .Include(b => b.DepartureOption)
            .ThenInclude(d => d.TravelPackage)
            .ThenInclude(p => p.DiscountRules)
            .Include(b => b.User)
            .Include(b => b.PaymentAttempts)
            .FirstOrDefaultAsync(b => b.Id == bookingId);
    }

    public async Task<IEnumerable<Booking>> GetUserBookingsAsync(string userId)
    {
        return await _context.Bookings
            .Include(b => b.DepartureOption)
            .ThenInclude(d => d.TravelPackage)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();
    }

    public async Task<int> GetActiveBookingsCountAsync(string userId)
    {
        return await _context.Bookings
            .Where(b => b.UserId == userId && 
                (b.Status == BookingStatus.PendingPayment || b.Status == BookingStatus.Confirmed))
            .CountAsync();
    }

    public async Task<bool> CanUserBookAsync(string userId)
    {
        var maxBookings = _configuration.GetValue<int>("BusinessRules:MaxActiveBookingsPerUser", 3);
        var activeCount = await GetActiveBookingsCountAsync(userId);
        return activeCount < maxBookings;
    }

    public async Task<bool> UpdateBookingStatusAsync(int bookingId, BookingStatus status)
    {
        var booking = await _context.Bookings.FindAsync(bookingId);
        if (booking == null) return false;

        booking.Status = status;
        if (status == BookingStatus.Confirmed)
        {
            booking.ConfirmedAt = DateTime.UtcNow;
        }
        else if (status == BookingStatus.Cancelled)
        {
            booking.CancelledAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task ReleaseExpiredPendingBookingsAsync()
    {
        var expiryTime = DateTime.UtcNow.AddMinutes(-30);

        var expiredBookings = await _context.Bookings
            .Include(b => b.DepartureOption)
            .Where(b => b.Status == BookingStatus.PendingPayment && b.CreatedAt < expiryTime)
            .ToListAsync();

        foreach (var booking in expiredBookings)
        {
            booking.Status = BookingStatus.Cancelled;
            booking.CancelledAt = DateTime.UtcNow;
            booking.CancellationReason = "Payment not received within 30 minutes";

            // Return rooms to inventory
            booking.DepartureOption.AvailableRooms += booking.RoomsBooked;
        }

        if (expiredBookings.Any())
        {
            await _context.SaveChangesAsync();
            _logger.LogInformation("Released {Count} expired pending bookings", expiredBookings.Count);

            // Notify waiting lists
            var departureIds = expiredBookings.Select(b => b.PackageDepartureOptionId).Distinct();
            foreach (var departureId in departureIds)
            {
                await _waitingListService.NotifyNextInLineAsync(departureId);
            }
        }
    }
}
