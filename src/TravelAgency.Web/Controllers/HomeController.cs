using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TravelAgency.Web.Data;
using TravelAgency.Web.Models.ViewModels;

namespace TravelAgency.Web.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<HomeController> _logger;

    public HomeController(ApplicationDbContext context, ILogger<HomeController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var totalTrips = await _context.TravelPackages.CountAsync(p => p.IsVisible);

        var featuredPackages = await _context.TravelPackages
            .Include(p => p.DepartureOptions)
            .Include(p => p.DiscountRules)
            .Include(p => p.Reviews)
            .Where(p => p.IsVisible)
            .OrderByDescending(p => p.Popularity)
            .Take(6)
            .Select(p => new PackageCardViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Destination = p.Destination,
                Country = p.Country,
                ImageUrl = p.ImageUrl,
                BasePrice = p.BasePrice,
                CurrentPrice = p.CurrentPrice,
                IsOnSale = p.IsOnSale,
                DiscountPercentage = p.DiscountPercentage,
                PackageType = p.PackageType,
                AgeRestriction = p.AgeRestriction,
                AvailableRooms = p.DepartureOptions.Where(d => d.IsActive).Sum(d => d.AvailableRooms),
                NextDepartureDate = p.DepartureOptions
                    .Where(d => d.IsActive && d.StartDate > DateTime.UtcNow)
                    .OrderBy(d => d.StartDate)
                    .Select(d => (DateTime?)d.StartDate)
                    .FirstOrDefault(),
                AverageRating = p.Reviews.Any() ? p.Reviews.Average(r => r.Rating) : 0,
                ReviewCount = p.Reviews.Count
            })
            .ToListAsync();

        var onSalePackages = await _context.TravelPackages
            .Include(p => p.DepartureOptions)
            .Include(p => p.DiscountRules)
            .Include(p => p.Reviews)
            .Where(p => p.IsVisible && p.DiscountRules.Any(d => 
                d.IsActive && d.StartDate <= DateTime.UtcNow && d.EndDate >= DateTime.UtcNow))
            .Take(4)
            .Select(p => new PackageCardViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Destination = p.Destination,
                Country = p.Country,
                ImageUrl = p.ImageUrl,
                BasePrice = p.BasePrice,
                CurrentPrice = p.CurrentPrice,
                IsOnSale = true,
                DiscountPercentage = p.DiscountPercentage,
                PackageType = p.PackageType,
                AgeRestriction = p.AgeRestriction,
                AvailableRooms = p.DepartureOptions.Where(d => d.IsActive).Sum(d => d.AvailableRooms),
                NextDepartureDate = p.DepartureOptions
                    .Where(d => d.IsActive && d.StartDate > DateTime.UtcNow)
                    .OrderBy(d => d.StartDate)
                    .Select(d => (DateTime?)d.StartDate)
                    .FirstOrDefault(),
                AverageRating = p.Reviews.Any() ? p.Reviews.Average(r => r.Rating) : 0,
                ReviewCount = p.Reviews.Count
            })
            .ToListAsync();

        var serviceReviews = await _context.ServiceReviews
            .Include(r => r.User)
            .Where(r => r.IsApproved && r.IsFeatured)
            .OrderByDescending(r => r.CreatedAt)
            .Take(6)
            .Select(r => new ServiceReviewViewModel
            {
                Id = r.Id,
                UserName = r.User.FirstName + " " + r.User.LastName.Substring(0, 1) + ".",
                Rating = r.Rating,
                Title = r.Title,
                Content = r.Content,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();

        var viewModel = new HomeViewModel
        {
            TotalTripsCount = totalTrips,
            FeaturedPackages = featuredPackages,
            OnSalePackages = onSalePackages,
            ServiceReviews = serviceReviews
        };

        return View(viewModel);
    }

    public IActionResult About()
    {
        return View();
    }

    public IActionResult Contact()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
    }
}
