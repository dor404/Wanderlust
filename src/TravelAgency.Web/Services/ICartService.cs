using TravelAgency.Web.Models.ViewModels;

namespace TravelAgency.Web.Services;

public interface ICartService
{
    Task<ShoppingCartViewModel> GetCartAsync();
    Task<(bool Success, string Message)> AddToCartAsync(int departureOptionId, int rooms, int guests);
    Task<bool> RemoveFromCartAsync(int departureOptionId);
    Task ClearCartAsync();
    Task<int> GetCartCountAsync();
    Task<(bool Success, string Message, List<int> BookingIds)> CheckoutAsync(string userId, string? specialRequests, string? clientFingerprint);
}
