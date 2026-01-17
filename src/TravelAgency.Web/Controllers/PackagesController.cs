using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TravelAgency.Web.Data;
using TravelAgency.Web.Models;
using TravelAgency.Web.Models.ViewModels;
using TravelAgency.Web.Services;

namespace TravelAgency.Web.Controllers;

public class PackagesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IWaitingListService _waitingListService;
    private readonly ILogger<PackagesController> _logger;

    public PackagesController(
        ApplicationDbContext context,
        IWaitingListService waitingListService,
        ILogger<PackagesController> logger)
    {
        _context = context;
        _waitingListService = waitingListService;
        _logger = logger;
    }

    public async Task<IActionResult> Index(
        string? search,
        string? destination,
        string? country,
        PackageType? type,
        decimal? minPrice,
        decimal? maxPrice,
        DateTime? dateFrom,
        DateTime? dateTo,
        bool onSaleOnly = false,
        string? sort = "popularity",
        int page = 1)
    {
        const int pageSize = 12;

        var query = _context.TravelPackages
            .Include(p => p.DepartureOptions)
            .Include(p => p.DiscountRules)
            .Include(p => p.Reviews)
            .Where(p => p.IsVisible)
            .AsQueryable();

        // Apply filters
        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchLower = search.ToLower();
            query = query.Where(p => 
                p.Name.ToLower().Contains(searchLower) ||
                p.Destination.ToLower().Contains(searchLower) ||
                p.Country.ToLower().Contains(searchLower) ||
                p.Description.ToLower().Contains(searchLower));
        }

        if (!string.IsNullOrWhiteSpace(destination))
        {
            query = query.Where(p => p.Destination == destination);
        }

        if (!string.IsNullOrWhiteSpace(country))
        {
            query = query.Where(p => p.Country == country);
        }

        if (type.HasValue)
        {
            query = query.Where(p => p.PackageType == type.Value);
        }

        if (minPrice.HasValue)
        {
            query = query.Where(p => p.BasePrice >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(p => p.BasePrice <= maxPrice.Value);
        }

        // Date filtering - check that the SAME departure matches both conditions
        if (dateFrom.HasValue && dateTo.HasValue)
        {
            query = query.Where(p => p.DepartureOptions.Any(d => 
                d.IsActive && 
                d.StartDate > DateTime.UtcNow &&
                d.StartDate >= dateFrom.Value && 
                d.StartDate <= dateTo.Value));
        }
        else if (dateFrom.HasValue)
        {
            query = query.Where(p => p.DepartureOptions.Any(d => 
                d.IsActive && 
                d.StartDate > DateTime.UtcNow &&
                d.StartDate >= dateFrom.Value));
        }
        else if (dateTo.HasValue)
        {
            query = query.Where(p => p.DepartureOptions.Any(d => 
                d.IsActive && 
                d.StartDate > DateTime.UtcNow &&
                d.StartDate <= dateTo.Value));
        }

        if (onSaleOnly)
        {
            query = query.Where(p => p.DiscountRules.Any(d => 
                d.IsActive && d.StartDate <= DateTime.UtcNow && d.EndDate >= DateTime.UtcNow));
        }

        // Apply sorting
        query = sort switch
        {
            "price_asc" => query.OrderBy(p => p.BasePrice),
            "price_desc" => query.OrderByDescending(p => p.BasePrice),
            "date" => query.OrderBy(p => p.DepartureOptions
                .Where(d => d.IsActive && d.StartDate > DateTime.UtcNow)
                .Min(d => d.StartDate)),
            "category" => query.OrderBy(p => p.PackageType).ThenByDescending(p => p.Popularity),
            _ => query.OrderByDescending(p => p.Popularity)
        };

        var totalCount = await query.CountAsync();
        var packages = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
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
                AvailableRooms = p.DepartureOptions.Where(d => d.IsActive && d.StartDate > DateTime.UtcNow).Sum(d => d.AvailableRooms),
                NextDepartureDate = p.DepartureOptions
                    .Where(d => d.IsActive && d.StartDate > DateTime.UtcNow)
                    .OrderBy(d => d.StartDate)
                    .Select(d => (DateTime?)d.StartDate)
                    .FirstOrDefault(),
                DepartureCount = p.DepartureOptions.Count(d => d.IsActive && d.StartDate > DateTime.UtcNow),
                Duration = p.DepartureOptions
                    .Where(d => d.IsActive && d.StartDate > DateTime.UtcNow)
                    .Select(d => (int?)d.Duration)
                    .FirstOrDefault(),
                AverageRating = p.Reviews.Any() ? p.Reviews.Average(r => r.Rating) : 0,
                ReviewCount = p.Reviews.Count
            })
            .ToListAsync();

        // Get filter options
        var allPackages = _context.TravelPackages.Where(p => p.IsVisible);
        var destinations = await allPackages.Select(p => p.Destination).Distinct().OrderBy(d => d).ToListAsync();
        var countries = await allPackages.Select(p => p.Country).Distinct().OrderBy(c => c).ToListAsync();

        var viewModel = new PackageListViewModel
        {
            Packages = packages,
            TotalCount = totalCount,
            CurrentPage = page,
            PageSize = pageSize,
            CurrentSort = sort,
            Filters = new PackageFilterViewModel
            {
                SearchQuery = search,
                Destination = destination,
                Country = country,
                PackageType = type,
                MinPrice = minPrice,
                MaxPrice = maxPrice,
                TravelDateFrom = dateFrom,
                TravelDateTo = dateTo,
                OnSaleOnly = onSaleOnly,
                AvailableDestinations = destinations,
                AvailableCountries = countries
            }
        };

        return View(viewModel);
    }

    public async Task<IActionResult> Details(int id)
    {
        var package = await _context.TravelPackages
            .Include(p => p.DepartureOptions)
            .Include(p => p.DiscountRules)
            .Include(p => p.Reviews)
            .ThenInclude(r => r.User)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsVisible);

        if (package == null)
        {
            return NotFound();
        }

        // Increment popularity on view
        package.Popularity++;
        await _context.SaveChangesAsync();

        var departureOptions = new List<DepartureOptionViewModel>();
        foreach (var d in package.DepartureOptions.Where(d => d.IsActive && d.StartDate > DateTime.UtcNow).OrderBy(d => d.StartDate))
        {
            var waitingCount = await _waitingListService.GetWaitingCountAsync(d.Id);
            departureOptions.Add(new DepartureOptionViewModel
            {
                Id = d.Id,
                StartDate = d.StartDate,
                EndDate = d.EndDate,
                Duration = d.Duration,
                AvailableRooms = d.AvailableRooms,
                TotalRooms = d.TotalRooms,
                Price = d.PriceOverride ?? package.CurrentPrice,
                IsBookable = d.IsBookable,
                IsSoldOut = d.IsSoldOut,
                LatestBookingDate = d.LatestBookingDate,
                WaitingListCount = waitingCount
            });
        }

        var viewModel = new PackageDetailViewModel
        {
            Id = package.Id,
            Name = package.Name,
            Destination = package.Destination,
            Country = package.Country,
            Description = package.Description,
            BasePrice = package.BasePrice,
            CurrentPrice = package.CurrentPrice,
            IsOnSale = package.IsOnSale,
            DiscountPercentage = package.DiscountPercentage,
            PackageType = package.PackageType,
            AgeRestriction = package.AgeRestriction,
            ImageUrl = package.ImageUrl,
            ImageUrl2 = package.ImageUrl2,
            ImageUrl3 = package.ImageUrl3,
            AverageRating = package.Reviews.Any() ? package.Reviews.Average(r => r.Rating) : 0,
            ReviewCount = package.Reviews.Count,
            DepartureOptions = departureOptions,
            Reviews = package.Reviews
                .Where(r => r.IsApproved)
                .OrderByDescending(r => r.CreatedAt)
                .Take(10)
                .Select(r => new ReviewViewModel
                {
                    Id = r.Id,
                    UserName = r.User.FirstName + " " + r.User.LastName.Substring(0, 1) + ".",
                    Rating = r.Rating,
                    Title = r.Title,
                    Content = r.Content,
                    CreatedAt = r.CreatedAt
                })
                .ToList()
        };

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> GetTripCount()
    {
        var count = await _context.TravelPackages.CountAsync(p => p.IsVisible);
        return Json(new { count });
    }
}
