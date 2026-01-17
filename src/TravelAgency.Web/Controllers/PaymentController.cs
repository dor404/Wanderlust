using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TravelAgency.Web.Models;
using TravelAgency.Web.Models.ViewModels;
using TravelAgency.Web.Services;

namespace TravelAgency.Web.Controllers;

[Authorize]
public class PaymentController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IBookingService _bookingService;
    private readonly IPaymentService _paymentService;
    private readonly ILogger<PaymentController> _logger;

    public PaymentController(
        UserManager<ApplicationUser> userManager,
        IBookingService bookingService,
        IPaymentService paymentService,
        ILogger<PaymentController> logger)
    {
        _userManager = userManager;
        _bookingService = bookingService;
        _paymentService = paymentService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Payment(int bookingId)
    {
        var userId = _userManager.GetUserId(User);
        var booking = await _bookingService.GetBookingWithDetailsAsync(bookingId);

        if (booking == null || booking.UserId != userId)
        {
            return NotFound();
        }

        if (booking.Status != BookingStatus.PendingPayment)
        {
            TempData["Error"] = "This booking has already been processed.";
            return RedirectToAction("Index", "Dashboard");
        }

        var viewModel = new PaymentViewModel
        {
            BookingId = bookingId,
            BookingDetails = new BookingConfirmationViewModel
            {
                BookingId = booking.Id,
                PackageName = booking.DepartureOption.TravelPackage.Name,
                Destination = booking.DepartureOption.TravelPackage.Destination,
                StartDate = booking.DepartureOption.StartDate,
                EndDate = booking.DepartureOption.EndDate,
                RoomsBooked = booking.RoomsBooked,
                NumberOfGuests = booking.NumberOfGuests,
                TotalPrice = booking.TotalPrice,
                Status = booking.Status
            }
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProcessPayment(PaymentViewModel model)
    {
        var userId = _userManager.GetUserId(User);
        var bookingToProcess = await _bookingService.GetBookingWithDetailsAsync(model.BookingId);

        if (bookingToProcess == null || bookingToProcess.UserId != userId)
        {
            return NotFound();
        }

        // For PayPal, we don't need card validation - redirect to PayPal immediately
        if (model.SelectedProvider == PaymentProvider.PayPal)
        {
            var returnUrl = Url.Action("PayPalReturn", "Payment", new { bookingId = model.BookingId }, Request.Scheme);
            var cancelUrl = Url.Action("PayPalCancel", "Payment", new { bookingId = model.BookingId }, Request.Scheme);
            
            var approvalUrl = await _paymentService.CreatePayPalOrderAsync(model.BookingId, returnUrl!, cancelUrl!);
            return Redirect(approvalUrl);
        }

        // For credit card payments, validate card fields
        if (string.IsNullOrWhiteSpace(model.CardholderName))
            ModelState.AddModelError(nameof(model.CardholderName), "Cardholder name is required");
        if (string.IsNullOrWhiteSpace(model.CardNumber))
            ModelState.AddModelError(nameof(model.CardNumber), "Card number is required");
        if (!model.ExpiryMonth.HasValue)
            ModelState.AddModelError(nameof(model.ExpiryMonth), "Expiry month is required");
        if (!model.ExpiryYear.HasValue)
            ModelState.AddModelError(nameof(model.ExpiryYear), "Expiry year is required");
        if (string.IsNullOrWhiteSpace(model.CVV))
            ModelState.AddModelError(nameof(model.CVV), "CVV is required");

        if (!ModelState.IsValid)
        {
            model.BookingDetails = new BookingConfirmationViewModel
            {
                BookingId = bookingToProcess.Id,
                PackageName = bookingToProcess.DepartureOption.TravelPackage.Name,
                Destination = bookingToProcess.DepartureOption.TravelPackage.Destination,
                StartDate = bookingToProcess.DepartureOption.StartDate,
                EndDate = bookingToProcess.DepartureOption.EndDate,
                RoomsBooked = bookingToProcess.RoomsBooked,
                NumberOfGuests = bookingToProcess.NumberOfGuests,
                TotalPrice = bookingToProcess.TotalPrice,
                Status = bookingToProcess.Status
            };
            return View("Payment", model);
        }

        // Process simulated payment
        var (success, message, payment) = await _paymentService.ProcessSimulatedPaymentAsync(
            model.BookingId,
            model.CardNumber!,
            model.ExpiryMonth!.Value,
            model.ExpiryYear!.Value,
            model.CVV!,
            model.CardholderName!);

        if (success)
        {
            TempData["Success"] = message;
            return RedirectToAction("Success", new { bookingId = model.BookingId });
        }
        else
        {
            TempData["Error"] = message;
            return RedirectToAction("Payment", new { bookingId = model.BookingId });
        }
    }

    [HttpGet]
    public async Task<IActionResult> PayPalReturn(int bookingId, string token)
    {
        var userId = _userManager.GetUserId(User);
        var booking = await _bookingService.GetBookingWithDetailsAsync(bookingId);

        if (booking == null || booking.UserId != userId)
        {
            return NotFound();
        }

        var (success, message, payment) = await _paymentService.CapturePayPalPaymentAsync(token, bookingId);

        if (success)
        {
            TempData["Success"] = message;
            return RedirectToAction("Success", new { bookingId });
        }
        else
        {
            TempData["Error"] = message;
            return RedirectToAction("Payment", new { bookingId });
        }
    }

    [HttpGet]
    public IActionResult PayPalCancel(int bookingId)
    {
        TempData["Warning"] = "Payment was cancelled. Your booking is still pending.";
        return RedirectToAction("Payment", new { bookingId });
    }

    [HttpGet]
    public async Task<IActionResult> Success(int bookingId)
    {
        var userId = _userManager.GetUserId(User);
        var booking = await _bookingService.GetBookingWithDetailsAsync(bookingId);

        if (booking == null || booking.UserId != userId)
        {
            return NotFound();
        }

        var viewModel = new PaymentResultViewModel
        {
            IsSuccess = true,
            Message = "Your payment was successful!",
            BookingId = booking.Id,
            PackageName = booking.DepartureOption.TravelPackage.Name,
            AmountPaid = booking.PricePaid,
            TransactionId = booking.PaymentAttempts.LastOrDefault()?.ProviderReferenceId,
            Provider = booking.PaymentAttempts.LastOrDefault()?.Provider ?? PaymentProvider.Simulated
        };

        return View(viewModel);
    }
}
