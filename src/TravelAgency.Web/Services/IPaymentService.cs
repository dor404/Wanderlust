using TravelAgency.Web.Models;
using TravelAgency.Web.Models.ViewModels;

namespace TravelAgency.Web.Services;

public interface IPaymentService
{
    Task<(bool Success, string Message, PaymentAttempt? Payment)> ProcessSimulatedPaymentAsync(
        int bookingId,
        string cardNumber,
        int expiryMonth,
        int expiryYear,
        string cvv,
        string cardholderName);

    Task<string> CreatePayPalOrderAsync(int bookingId, string returnUrl, string cancelUrl);
    
    Task<(bool Success, string Message, PaymentAttempt? Payment)> CapturePayPalPaymentAsync(
        string orderId, 
        int bookingId);

    Task<PaymentAttempt?> GetPaymentAttemptAsync(int paymentId);
    Task<IEnumerable<PaymentAttempt>> GetBookingPaymentsAsync(int bookingId);
}
