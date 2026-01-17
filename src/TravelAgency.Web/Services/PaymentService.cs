using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TravelAgency.Web.Data;
using TravelAgency.Web.Models;

namespace TravelAgency.Web.Services;

public class PaymentService : IPaymentService
{
    private readonly ApplicationDbContext _context;
    private readonly IBookingService _bookingService;
    private readonly PayPalSettings _payPalSettings;
    private readonly ILogger<PaymentService> _logger;
    private readonly IHttpClientFactory _httpClientFactory;

    public PaymentService(
        ApplicationDbContext context,
        IBookingService bookingService,
        IOptions<PayPalSettings> payPalSettings,
        ILogger<PaymentService> logger,
        IHttpClientFactory httpClientFactory)
    {
        _context = context;
        _bookingService = bookingService;
        _payPalSettings = payPalSettings.Value;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
    }

    private string PayPalBaseUrl => _payPalSettings.Mode == "sandbox" 
        ? "https://api-m.sandbox.paypal.com" 
        : "https://api-m.paypal.com";

    private async Task<string> GetPayPalAccessTokenAsync()
    {
        var client = _httpClientFactory.CreateClient();
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_payPalSettings.ClientId}:{_payPalSettings.ClientSecret}"));
        
        var request = new HttpRequestMessage(HttpMethod.Post, $"{PayPalBaseUrl}/v1/oauth2/token");
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        request.Content = new StringContent("grant_type=client_credentials", Encoding.UTF8, "application/x-www-form-urlencoded");
        
        var response = await client.SendAsync(request);
        var responseContent = await response.Content.ReadAsStringAsync();
        
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Failed to get PayPal access token: {Response}", responseContent);
            throw new Exception("Failed to authenticate with PayPal");
        }
        
        using var doc = JsonDocument.Parse(responseContent);
        return doc.RootElement.GetProperty("access_token").GetString()!;
    }

    public async Task<(bool Success, string Message, PaymentAttempt? Payment)> ProcessSimulatedPaymentAsync(
        int bookingId,
        string cardNumber,
        int expiryMonth,
        int expiryYear,
        string cvv,
        string cardholderName)
    {
        var booking = await _context.Bookings
            .Include(b => b.DepartureOption)
            .ThenInclude(d => d.TravelPackage)
            .FirstOrDefaultAsync(b => b.Id == bookingId);

        if (booking == null)
        {
            return (false, "Booking not found.", null);
        }

        if (booking.Status != BookingStatus.PendingPayment)
        {
            return (false, "This booking has already been paid or cancelled.", null);
        }

        // Validate card (basic validation - we NEVER store the full card number)
        var validationResult = ValidateCard(cardNumber, expiryMonth, expiryYear, cvv);
        if (!validationResult.IsValid)
        {
            return (false, validationResult.Message, null);
        }

        // Create payment attempt - only store last 4 digits
        var payment = new PaymentAttempt
        {
            BookingId = bookingId,
            Provider = PaymentProvider.Simulated,
            Amount = booking.TotalPrice,
            CardLastFour = cardNumber.Length >= 4 ? cardNumber[^4..] : null,
            CardType = GetCardType(cardNumber),
            ProviderReferenceId = $"SIM-{Guid.NewGuid():N}".Substring(0, 20)
        };

        // Simulate payment processing
        var isSuccessful = SimulatePaymentResult(cardNumber);

        if (isSuccessful)
        {
            payment.Status = PaymentStatus.Successful;
            payment.CompletedAt = DateTime.UtcNow;
            payment.ProviderResponse = "Payment processed successfully";

            _context.PaymentAttempts.Add(payment);
            await _context.SaveChangesAsync();

            // Confirm the booking
            await _bookingService.ConfirmBookingAsync(bookingId);

            _logger.LogInformation("Payment {PaymentId} successful for booking {BookingId}", payment.Id, bookingId);

            return (true, "Payment processed successfully!", payment);
        }
        else
        {
            payment.Status = PaymentStatus.Failed;
            payment.CompletedAt = DateTime.UtcNow;
            payment.ProviderResponse = "Payment declined by issuer";

            _context.PaymentAttempts.Add(payment);
            await _context.SaveChangesAsync();

            _logger.LogWarning("Payment {PaymentId} failed for booking {BookingId}", payment.Id, bookingId);

            return (false, "Payment was declined. Please check your card details and try again.", payment);
        }
    }

    public async Task<string> CreatePayPalOrderAsync(int bookingId, string returnUrl, string cancelUrl)
    {
        var booking = await _context.Bookings
            .Include(b => b.DepartureOption)
            .ThenInclude(d => d.TravelPackage)
            .FirstOrDefaultAsync(b => b.Id == bookingId);

        if (booking == null)
        {
            throw new InvalidOperationException("Booking not found.");
        }

        try
        {
            var accessToken = await GetPayPalAccessTokenAsync();
            var client = _httpClientFactory.CreateClient();
            
            var orderRequest = new
            {
                intent = "CAPTURE",
                purchase_units = new[]
                {
                    new
                    {
                        reference_id = bookingId.ToString(),
                        description = $"Booking for {booking.DepartureOption.TravelPackage.Name}",
                        amount = new
                        {
                            currency_code = _payPalSettings.Currency ?? "USD",
                            value = booking.TotalPrice.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)
                        }
                    }
                },
                application_context = new
                {
                    return_url = returnUrl,
                    cancel_url = cancelUrl,
                    brand_name = "Wanderlust Travel Agency",
                    landing_page = "LOGIN",
                    user_action = "PAY_NOW"
                }
            };

            var request = new HttpRequestMessage(HttpMethod.Post, $"{PayPalBaseUrl}/v2/checkout/orders");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            request.Content = new StringContent(JsonSerializer.Serialize(orderRequest), Encoding.UTF8, "application/json");
            
            var response = await client.SendAsync(request);
            var responseContent = await response.Content.ReadAsStringAsync();
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Failed to create PayPal order: {Response}", responseContent);
                throw new Exception($"Failed to create PayPal order: {responseContent}");
            }
            
            using var doc = JsonDocument.Parse(responseContent);
            var orderId = doc.RootElement.GetProperty("id").GetString()!;
            
            // Find the approval URL
            string? approvalUrl = null;
            foreach (var link in doc.RootElement.GetProperty("links").EnumerateArray())
            {
                if (link.GetProperty("rel").GetString() == "approve")
                {
                    approvalUrl = link.GetProperty("href").GetString();
                    break;
                }
            }
            
            if (string.IsNullOrEmpty(approvalUrl))
            {
                throw new Exception("PayPal did not return an approval URL");
            }
            
            // Store pending payment
            var payment = new PaymentAttempt
            {
                BookingId = bookingId,
                Provider = PaymentProvider.PayPal,
                Amount = booking.TotalPrice,
                Status = PaymentStatus.Pending,
                ProviderReferenceId = orderId
            };

            _context.PaymentAttempts.Add(payment);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Created PayPal order {OrderId} for booking {BookingId}", orderId, bookingId);

            return approvalUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating PayPal order for booking {BookingId}", bookingId);
            throw;
        }
    }

    public async Task<(bool Success, string Message, PaymentAttempt? Payment)> CapturePayPalPaymentAsync(
        string orderId,
        int bookingId)
    {
        var payment = await _context.PaymentAttempts
            .FirstOrDefaultAsync(p => p.ProviderReferenceId == orderId && p.BookingId == bookingId);

        if (payment == null)
        {
            return (false, "Payment record not found.", null);
        }

        if (payment.Status != PaymentStatus.Pending)
        {
            return (false, "This payment has already been processed.", payment);
        }

        try
        {
            var accessToken = await GetPayPalAccessTokenAsync();
            var client = _httpClientFactory.CreateClient();
            
            var request = new HttpRequestMessage(HttpMethod.Post, $"{PayPalBaseUrl}/v2/checkout/orders/{orderId}/capture");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
            
            var response = await client.SendAsync(request);
            var responseContent = await response.Content.ReadAsStringAsync();
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Failed to capture PayPal payment: {Response}", responseContent);
                payment.Status = PaymentStatus.Failed;
                payment.CompletedAt = DateTime.UtcNow;
                payment.ProviderResponse = responseContent;
                await _context.SaveChangesAsync();
                return (false, "Failed to capture PayPal payment. Please try again.", payment);
            }
            
            using var doc = JsonDocument.Parse(responseContent);
            var status = doc.RootElement.GetProperty("status").GetString();
            
            if (status == "COMPLETED")
            {
                payment.Status = PaymentStatus.Successful;
                payment.CompletedAt = DateTime.UtcNow;
                payment.ProviderResponse = "PayPal payment captured successfully";

                await _context.SaveChangesAsync();

                // Confirm the booking
                await _bookingService.ConfirmBookingAsync(bookingId);

                _logger.LogInformation("PayPal payment {OrderId} captured for booking {BookingId}", orderId, bookingId);

                return (true, "PayPal payment successful!", payment);
            }
            else
            {
                payment.Status = PaymentStatus.Failed;
                payment.CompletedAt = DateTime.UtcNow;
                payment.ProviderResponse = $"PayPal status: {status}";
                await _context.SaveChangesAsync();
                return (false, $"Payment not completed. Status: {status}", payment);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error capturing PayPal payment for order {OrderId}", orderId);
            payment.Status = PaymentStatus.Failed;
            payment.CompletedAt = DateTime.UtcNow;
            payment.ProviderResponse = ex.Message;
            await _context.SaveChangesAsync();
            return (false, "An error occurred while processing your payment.", payment);
        }
    }

    public async Task<PaymentAttempt?> GetPaymentAttemptAsync(int paymentId)
    {
        return await _context.PaymentAttempts
            .Include(p => p.Booking)
            .FirstOrDefaultAsync(p => p.Id == paymentId);
    }

    public async Task<IEnumerable<PaymentAttempt>> GetBookingPaymentsAsync(int bookingId)
    {
        return await _context.PaymentAttempts
            .Where(p => p.BookingId == bookingId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    private (bool IsValid, string Message) ValidateCard(string cardNumber, int expiryMonth, int expiryYear, string cvv)
    {
        // Remove spaces and dashes
        cardNumber = cardNumber.Replace(" ", "").Replace("-", "");

        // Basic Luhn check
        if (!IsValidLuhn(cardNumber))
        {
            return (false, "Invalid card number. Please check and try again.");
        }

        // Check expiry
        var now = DateTime.UtcNow;
        if (expiryYear < now.Year || (expiryYear == now.Year && expiryMonth < now.Month))
        {
            return (false, "Your card has expired. Please use a different card.");
        }

        // Check CVV format
        if (cvv.Length < 3 || cvv.Length > 4 || !cvv.All(char.IsDigit))
        {
            return (false, "Invalid CVV. Please enter the 3 or 4 digit security code.");
        }

        return (true, "Card is valid");
    }

    private bool IsValidLuhn(string number)
    {
        if (string.IsNullOrEmpty(number) || !number.All(char.IsDigit))
            return false;

        var sum = 0;
        var alternate = false;

        for (int i = number.Length - 1; i >= 0; i--)
        {
            var digit = number[i] - '0';

            if (alternate)
            {
                digit *= 2;
                if (digit > 9)
                    digit -= 9;
            }

            sum += digit;
            alternate = !alternate;
        }

        return sum % 10 == 0;
    }

    private string GetCardType(string cardNumber)
    {
        cardNumber = cardNumber.Replace(" ", "").Replace("-", "");
        
        if (cardNumber.StartsWith("4"))
            return "Visa";
        if (cardNumber.StartsWith("5"))
            return "Mastercard";
        if (cardNumber.StartsWith("37") || cardNumber.StartsWith("34"))
            return "American Express";
        if (cardNumber.StartsWith("6"))
            return "Discover";
        
        return "Unknown";
    }

    private bool SimulatePaymentResult(string cardNumber)
    {
        // For testing: cards ending in 0000 will fail
        // All other cards succeed
        return !cardNumber.EndsWith("0000");
    }
}
