using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TravelAgency.Web.Models;
using TravelAgency.Web.Models.ViewModels;
using TravelAgency.Web.Services;

namespace TravelAgency.Web.Controllers;

public class CartController : Controller
{
    private readonly ICartService _cartService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<CartController> _logger;

    public CartController(
        ICartService cartService,
        UserManager<ApplicationUser> userManager,
        ILogger<CartController> logger)
    {
        _cartService = cartService;
        _userManager = userManager;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cart = await _cartService.GetCartAsync();
        return View(cart);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int departureOptionId, int rooms = 1, int guests = 1)
    {
        var (success, message) = await _cartService.AddToCartAsync(departureOptionId, rooms, guests);

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            var cartCount = await _cartService.GetCartCountAsync();
            return Json(new { success, message, cartCount });
        }

        if (success)
        {
            TempData["Success"] = message;
        }
        else
        {
            TempData["Error"] = message;
        }

        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int departureOptionId)
    {
        await _cartService.RemoveFromCartAsync(departureOptionId);

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            var cart = await _cartService.GetCartAsync();
            return Json(new { success = true, cartCount = cart.ItemCount, subtotal = cart.Subtotal });
        }

        TempData["Success"] = "Item removed from cart.";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear()
    {
        await _cartService.ClearCartAsync();
        TempData["Success"] = "Cart cleared.";
        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> GetCartCount()
    {
        var count = await _cartService.GetCartCountAsync();
        return Json(new { count });
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Checkout()
    {
        var cart = await _cartService.GetCartAsync();
        
        if (cart.IsEmpty)
        {
            TempData["Error"] = "Your cart is empty.";
            return RedirectToAction("Index");
        }

        return View(cart);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProcessCheckout(string? specialRequests)
    {
        var userId = _userManager.GetUserId(User);
        var clientFingerprint = $"{Request.Headers.UserAgent}_{HttpContext.Connection.RemoteIpAddress}";

        var (success, message, bookingIds) = await _cartService.CheckoutAsync(userId!, specialRequests, clientFingerprint);

        if (!success)
        {
            TempData["Error"] = message;
            return RedirectToAction("Index");
        }

        // If we have bookings, redirect to payment
        if (bookingIds.Count == 1)
        {
            return RedirectToAction("Payment", "Payment", new { bookingId = bookingIds[0] });
        }
        else if (bookingIds.Count > 1)
        {
            // For multiple bookings, redirect to a combined payment page or process sequentially
            TempData["Success"] = message;
            TempData["PendingBookings"] = string.Join(",", bookingIds);
            return RedirectToAction("Index", "Dashboard");
        }

        TempData["Error"] = "No bookings were created.";
        return RedirectToAction("Index");
    }
}
