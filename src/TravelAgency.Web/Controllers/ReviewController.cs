using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TravelAgency.Web.Data;
using TravelAgency.Web.Models;
using TravelAgency.Web.Models.ViewModels;

namespace TravelAgency.Web.Controllers;

[Authorize]
public class ReviewController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<ReviewController> _logger;

    public ReviewController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        ILogger<ReviewController> logger)
    {
        _context = context;
        _userManager = userManager;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> CreateTripReview(int packageId)
    {
        var userId = _userManager.GetUserId(User);
        
        // Check if user has completed a booking for this package
        var hasCompletedBooking = await _context.Bookings
            .AnyAsync(b => b.UserId == userId 
                && b.DepartureOption.TravelPackageId == packageId
                && (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Completed)
                && b.DepartureOption.EndDate < DateTime.UtcNow);

        if (!hasCompletedBooking)
        {
            TempData["Error"] = "You can only review trips you have completed.";
            return RedirectToAction("Details", "Packages", new { id = packageId });
        }

        // Check if already reviewed
        var existingReview = await _context.TripReviews
            .AnyAsync(r => r.UserId == userId && r.TravelPackageId == packageId);

        if (existingReview)
        {
            TempData["Error"] = "You have already reviewed this trip.";
            return RedirectToAction("Details", "Packages", new { id = packageId });
        }

        var package = await _context.TravelPackages.FindAsync(packageId);
        if (package == null)
        {
            return NotFound();
        }

        var viewModel = new CreateReviewViewModel
        {
            TravelPackageId = packageId,
            PackageName = package.Name,
            IsServiceReview = false
        };

        return View("Create", viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> CreateServiceReview()
    {
        var userId = _userManager.GetUserId(User);
        
        // Check if user already has a service review
        var existingReview = await _context.ServiceReviews
            .AnyAsync(r => r.UserId == userId);

        if (existingReview)
        {
            TempData["Error"] = "You have already submitted a service review. Thank you!";
            return RedirectToAction("Index", "Dashboard");
        }

        var viewModel = new CreateReviewViewModel
        {
            IsServiceReview = true
        };

        return View("Create", viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateReviewViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var userId = _userManager.GetUserId(User);

        if (model.IsServiceReview)
        {
            // Check if user already has a service review
            var existingReview = await _context.ServiceReviews
                .AnyAsync(r => r.UserId == userId);

            if (existingReview)
            {
                TempData["Error"] = "You have already submitted a service review.";
                return RedirectToAction("Index", "Dashboard");
            }

            var serviceReview = new ServiceReview
            {
                UserId = userId!,
                Rating = model.Rating,
                Title = model.Title,
                Content = model.Content,
                IsApproved = true,
                IsFeatured = true // Auto-feature so it appears on homepage
            };

            _context.ServiceReviews.Add(serviceReview);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Thank you for your feedback! Your review will appear on our homepage.";
            return RedirectToAction("Index", "Dashboard");
        }
        else
        {
            if (!model.TravelPackageId.HasValue)
            {
                return BadRequest();
            }

            var tripReview = new TripReview
            {
                UserId = userId!,
                TravelPackageId = model.TravelPackageId.Value,
                Rating = model.Rating,
                Title = model.Title,
                Content = model.Content,
                IsApproved = true // Auto-approve for now
            };

            _context.TripReviews.Add(tripReview);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Thank you for your review!";
            return RedirectToAction("Details", "Packages", new { id = model.TravelPackageId });
        }
    }
}
