using Microsoft.EntityFrameworkCore;
using TravelAgency.Web.Data;
using TravelAgency.Web.Models;

namespace TravelAgency.Web.Services;

public class WaitingListService : IWaitingListService
{
    private readonly ApplicationDbContext _context;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<WaitingListService> _logger;

    public WaitingListService(
        ApplicationDbContext context,
        IEmailService emailService,
        IConfiguration configuration,
        ILogger<WaitingListService> logger)
    {
        _context = context;
        _emailService = emailService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<(bool Success, string Message, int? Position)> JoinWaitingListAsync(
        string userId, 
        int departureOptionId)
    {
        // Check if already on waiting list
        var existingEntry = await _context.WaitingListEntries
            .FirstOrDefaultAsync(w => w.UserId == userId && 
                w.PackageDepartureOptionId == departureOptionId &&
                (w.Status == WaitingListStatus.Waiting || w.Status == WaitingListStatus.Invited));

        if (existingEntry != null)
        {
            return (false, "You are already on the waiting list for this trip.", existingEntry.Position);
        }

        // Get departure option
        var departureOption = await _context.PackageDepartureOptions
            .Include(d => d.TravelPackage)
            .FirstOrDefaultAsync(d => d.Id == departureOptionId);

        if (departureOption == null)
        {
            return (false, "Departure option not found.", null);
        }

        // Get current max position
        var maxPosition = await _context.WaitingListEntries
            .Where(w => w.PackageDepartureOptionId == departureOptionId)
            .MaxAsync(w => (int?)w.Position) ?? 0;

        var entry = new WaitingListEntry
        {
            UserId = userId,
            PackageDepartureOptionId = departureOptionId,
            Position = maxPosition + 1,
            Status = WaitingListStatus.Waiting
        };

        _context.WaitingListEntries.Add(entry);
        await _context.SaveChangesAsync();

        _logger.LogInformation("User {UserId} joined waiting list for departure {DepartureId} at position {Position}",
            userId, departureOptionId, entry.Position);

        return (true, $"You have been added to the waiting list at position {entry.Position}.", entry.Position);
    }

    public async Task<(bool Success, string Message)> LeaveWaitingListAsync(string userId, int departureOptionId)
    {
        var entry = await _context.WaitingListEntries
            .Include(w => w.DepartureOption)
            .FirstOrDefaultAsync(w => w.UserId == userId && 
                w.PackageDepartureOptionId == departureOptionId &&
                (w.Status == WaitingListStatus.Waiting || w.Status == WaitingListStatus.Invited));

        if (entry == null)
        {
            return (false, "You are not on the waiting list for this trip.");
        }

        var wasInvited = entry.Status == WaitingListStatus.Invited;
        entry.Status = WaitingListStatus.Cancelled;
        
        // Clear the reservation if this user had one
        if (wasInvited && entry.DepartureOption.ReservedForUserId == userId)
        {
            entry.DepartureOption.ReservedForUserId = null;
            entry.DepartureOption.ReservedUntil = null;
        }
        
        await _context.SaveChangesAsync();

        // If this was an invited entry, invite the next person
        if (wasInvited)
        {
            await NotifyNextInLineAsync(departureOptionId);
        }

        _logger.LogInformation("User {UserId} left waiting list for departure {DepartureId}", userId, departureOptionId);

        return (true, "You have been removed from the waiting list.");
    }

    public async Task NotifyNextInLineAsync(int departureOptionId)
    {
        // Check if there are available rooms
        var departureOption = await _context.PackageDepartureOptions
            .Include(d => d.TravelPackage)
            .FirstOrDefaultAsync(d => d.Id == departureOptionId);

        if (departureOption == null || departureOption.AvailableRooms <= 0)
        {
            return;
        }

        // Check if someone is already invited
        var currentlyInvited = await _context.WaitingListEntries
            .AnyAsync(w => w.PackageDepartureOptionId == departureOptionId && 
                w.Status == WaitingListStatus.Invited &&
                w.ExpiresAt > DateTime.UtcNow);

        if (currentlyInvited)
        {
            return;
        }

        // Get next person in line
        var nextInLine = await _context.WaitingListEntries
            .Include(w => w.User)
            .Where(w => w.PackageDepartureOptionId == departureOptionId && 
                w.Status == WaitingListStatus.Waiting)
            .OrderBy(w => w.Position)
            .FirstOrDefaultAsync();

        if (nextInLine == null)
        {
            return;
        }

        var expiryHours = _configuration.GetValue<int>("BusinessRules:WaitingListInvitationExpiryHours", 24);

        nextInLine.Status = WaitingListStatus.Invited;
        nextInLine.InvitedAt = DateTime.UtcNow;
        nextInLine.ExpiresAt = DateTime.UtcNow.AddHours(expiryHours);

        // Reserve the room exclusively for this user
        departureOption.ReservedForUserId = nextInLine.UserId;
        departureOption.ReservedUntil = nextInLine.ExpiresAt;

        await _context.SaveChangesAsync();

        // Send email notification
        await _emailService.SendWaitingListInvitationAsync(nextInLine, departureOption);

        _logger.LogInformation("User {UserId} invited from waiting list for departure {DepartureId}",
            nextInLine.UserId, departureOptionId);
    }

    public async Task<WaitingListEntry?> GetUserWaitingListEntryAsync(string userId, int departureOptionId)
    {
        return await _context.WaitingListEntries
            .Include(w => w.DepartureOption)
            .ThenInclude(d => d.TravelPackage)
            .FirstOrDefaultAsync(w => w.UserId == userId && 
                w.PackageDepartureOptionId == departureOptionId &&
                (w.Status == WaitingListStatus.Waiting || w.Status == WaitingListStatus.Invited));
    }

    public async Task<IEnumerable<WaitingListEntry>> GetUserWaitingListEntriesAsync(string userId)
    {
        return await _context.WaitingListEntries
            .Include(w => w.DepartureOption)
            .ThenInclude(d => d.TravelPackage)
            .Where(w => w.UserId == userId &&
                (w.Status == WaitingListStatus.Waiting || w.Status == WaitingListStatus.Invited))
            .OrderBy(w => w.CreatedAt)
            .ToListAsync();
    }

    public async Task<int> GetWaitingCountAsync(int departureOptionId)
    {
        return await _context.WaitingListEntries
            .Where(w => w.PackageDepartureOptionId == departureOptionId &&
                (w.Status == WaitingListStatus.Waiting || w.Status == WaitingListStatus.Invited))
            .CountAsync();
    }

    public Task<string> GetEstimatedWaitTimeAsync(int departureOptionId, int position)
    {
        // Simple heuristic: estimate based on historical cancellation rate
        // In a real system, this would be calculated from actual data
        var averageDaysPerCancellation = 3; // Assume ~1 cancellation every 3 days
        var estimatedDays = position * averageDaysPerCancellation;

        if (estimatedDays == 0)
        {
            return Task.FromResult("You may be notified soon");
        }
        if (estimatedDays < 7)
        {
            return Task.FromResult($"Approximately {estimatedDays} days");
        }
        if (estimatedDays < 30)
        {
            return Task.FromResult($"Approximately {estimatedDays / 7} week(s)");
        }
        return Task.FromResult("Estimated wait time exceeds 1 month");
    }

    public async Task<bool> IsUsersTurnAsync(string userId, int departureOptionId)
    {
        var entry = await _context.WaitingListEntries
            .FirstOrDefaultAsync(w => w.UserId == userId &&
                w.PackageDepartureOptionId == departureOptionId &&
                w.Status == WaitingListStatus.Invited &&
                w.ExpiresAt > DateTime.UtcNow);

        return entry != null;
    }

    public async Task ExpireOldInvitationsAsync()
    {
        var expiredInvitations = await _context.WaitingListEntries
            .Include(w => w.DepartureOption)
            .Where(w => w.Status == WaitingListStatus.Invited && w.ExpiresAt <= DateTime.UtcNow)
            .ToListAsync();

        foreach (var entry in expiredInvitations)
        {
            entry.Status = WaitingListStatus.Expired;
            
            // Clear the reservation for this departure
            if (entry.DepartureOption.ReservedForUserId == entry.UserId)
            {
                entry.DepartureOption.ReservedForUserId = null;
                entry.DepartureOption.ReservedUntil = null;
            }
        }

        if (expiredInvitations.Any())
        {
            await _context.SaveChangesAsync();
            _logger.LogInformation("Expired {Count} waiting list invitations", expiredInvitations.Count);

            // Notify next in line for each departure
            var departureIds = expiredInvitations.Select(e => e.PackageDepartureOptionId).Distinct();
            foreach (var departureId in departureIds)
            {
                await NotifyNextInLineAsync(departureId);
            }
        }
    }
}
