using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TravelAgency.Web.Data;
using TravelAgency.Web.Models;
using TravelAgency.Web.Models.ViewModels;

namespace TravelAgency.Web.Services;

public class CartService : ICartService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ApplicationDbContext _context;
    private readonly IBookingService _bookingService;
    private readonly ILogger<CartService> _logger;
    private const string CartSessionKey = "ShoppingCart";

    public CartService(
        IHttpContextAccessor httpContextAccessor,
        ApplicationDbContext context,
        IBookingService bookingService,
        ILogger<CartService> logger)
    {
        _httpContextAccessor = httpContextAccessor;
        _context = context;
        _bookingService = bookingService;
        _logger = logger;
    }

    public Task<ShoppingCartViewModel> GetCartAsync()
    {
        var cart = GetCartFromSession();
        return Task.FromResult(cart);
    }

    public async Task<(bool Success, string Message)> AddToCartAsync(int departureOptionId, int rooms, int guests)
    {
        var departure = await _context.PackageDepartureOptions
            .Include(d => d.TravelPackage)
            .FirstOrDefaultAsync(d => d.Id == departureOptionId);

        if (departure == null)
        {
            return (false, "Departure option not found.");
        }

        if (!departure.IsActive)
        {
            return (false, "This departure is no longer available.");
        }

        if (departure.AvailableRooms < rooms)
        {
            if (departure.AvailableRooms == 0)
            {
                return (false, "This trip is sold out.");
            }
            return (false, $"Only {departure.AvailableRooms} room(s) available.");
        }

        var cart = GetCartFromSession();

        // Check if already in cart
        var existingItem = cart.Items.FirstOrDefault(i => i.DepartureOptionId == departureOptionId);
        if (existingItem != null)
        {
            existingItem.RoomsToBook = rooms;
            existingItem.NumberOfGuests = guests;
        }
        else
        {
            cart.Items.Add(new CartItem
            {
                DepartureOptionId = departureOptionId,
                PackageName = departure.TravelPackage.Name,
                Destination = departure.TravelPackage.Destination,
                Country = departure.TravelPackage.Country,
                ImageUrl = departure.TravelPackage.ImageUrl,
                StartDate = departure.StartDate,
                EndDate = departure.EndDate,
                Duration = departure.Duration,
                PricePerPerson = departure.EffectivePrice,
                RoomsToBook = rooms,
                NumberOfGuests = guests
            });
        }

        SaveCartToSession(cart);
        return (true, "Added to cart successfully!");
    }

    public Task<bool> RemoveFromCartAsync(int departureOptionId)
    {
        var cart = GetCartFromSession();
        var item = cart.Items.FirstOrDefault(i => i.DepartureOptionId == departureOptionId);
        
        if (item != null)
        {
            cart.Items.Remove(item);
            SaveCartToSession(cart);
            return Task.FromResult(true);
        }

        return Task.FromResult(false);
    }

    public Task ClearCartAsync()
    {
        SaveCartToSession(new ShoppingCartViewModel());
        return Task.CompletedTask;
    }

    public Task<int> GetCartCountAsync()
    {
        var cart = GetCartFromSession();
        return Task.FromResult(cart.ItemCount);
    }

    public async Task<(bool Success, string Message, List<int> BookingIds)> CheckoutAsync(
        string userId, 
        string? specialRequests, 
        string? clientFingerprint)
    {
        var cart = GetCartFromSession();
        
        if (cart.IsEmpty)
        {
            return (false, "Your cart is empty.", new List<int>());
        }

        var bookingIds = new List<int>();
        var errors = new List<string>();

        foreach (var item in cart.Items)
        {
            var (success, message, bookingId) = await _bookingService.CreateBookingAsync(
                userId,
                item.DepartureOptionId,
                item.RoomsToBook,
                item.NumberOfGuests,
                specialRequests,
                clientFingerprint);

            if (success && bookingId.HasValue)
            {
                bookingIds.Add(bookingId.Value);
            }
            else
            {
                errors.Add($"{item.PackageName}: {message}");
            }
        }

        if (bookingIds.Any())
        {
            // Clear successfully booked items from cart
            await ClearCartAsync();
        }

        if (errors.Any() && !bookingIds.Any())
        {
            return (false, string.Join(" | ", errors), bookingIds);
        }

        if (errors.Any())
        {
            return (true, $"Some items could not be booked: {string.Join(" | ", errors)}", bookingIds);
        }

        return (true, "All items booked successfully!", bookingIds);
    }

    private ShoppingCartViewModel GetCartFromSession()
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        if (session == null)
        {
            return new ShoppingCartViewModel();
        }

        var cartJson = session.GetString(CartSessionKey);
        if (string.IsNullOrEmpty(cartJson))
        {
            return new ShoppingCartViewModel();
        }

        try
        {
            return JsonSerializer.Deserialize<ShoppingCartViewModel>(cartJson) ?? new ShoppingCartViewModel();
        }
        catch
        {
            return new ShoppingCartViewModel();
        }
    }

    private void SaveCartToSession(ShoppingCartViewModel cart)
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        if (session == null) return;

        var cartJson = JsonSerializer.Serialize(cart);
        session.SetString(CartSessionKey, cartJson);
    }
}
