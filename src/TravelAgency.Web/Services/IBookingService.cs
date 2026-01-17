using TravelAgency.Web.Models;
using TravelAgency.Web.Models.ViewModels;

namespace TravelAgency.Web.Services;

public interface IBookingService
{
    Task<(bool Success, string Message, int? BookingId)> CreateBookingAsync(
        string userId, 
        int departureOptionId, 
        int roomsToBook, 
        int numberOfGuests,
        string? specialRequests,
        string? clientFingerprint);

    Task<(bool Success, string Message)> ConfirmBookingAsync(int bookingId);
    
    Task<(bool Success, string Message, decimal RefundAmount)> CancelBookingAsync(
        int bookingId, 
        string userId, 
        string? reason);

    Task<Booking?> GetBookingAsync(int bookingId);
    Task<Booking?> GetBookingWithDetailsAsync(int bookingId);
    Task<IEnumerable<Booking>> GetUserBookingsAsync(string userId);
    Task<int> GetActiveBookingsCountAsync(string userId);
    Task<bool> CanUserBookAsync(string userId);
    Task<bool> UpdateBookingStatusAsync(int bookingId, BookingStatus status);
    Task ReleaseExpiredPendingBookingsAsync();
}
