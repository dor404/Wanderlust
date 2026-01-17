using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TravelAgency.Web.Data;
using TravelAgency.Web.Models;
using TravelAgency.Web.Models.ViewModels;

namespace TravelAgency.Web.Areas.Admin.Controllers;

public class PackagesController : AdminBaseController
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<PackagesController> _logger;

    public PackagesController(ApplicationDbContext context, ILogger<PackagesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var packages = await _context.TravelPackages
            .Include(p => p.DepartureOptions)
            .Include(p => p.DiscountRules)
            .OrderBy(p => p.Name)
            .ToListAsync();

        return View(packages);
    }

    public IActionResult Create()
    {
        return View(new PackageCreateEditViewModel { IsVisible = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PackageCreateEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var package = new TravelPackage
        {
            Name = model.Name,
            Destination = model.Destination,
            Country = model.Country,
            Description = model.Description,
            BasePrice = model.BasePrice,
            PackageType = model.PackageType,
            MinimumAge = model.MinimumAge,
            MaximumAge = model.MaximumAge,
            IsVisible = model.IsVisible,
            ImageUrl = model.ImageUrl,
            ImageUrl2 = model.ImageUrl2,
            ImageUrl3 = model.ImageUrl3
        };

        _context.TravelPackages.Add(package);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Package created successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var package = await _context.TravelPackages.FindAsync(id);
        if (package == null)
        {
            return NotFound();
        }

        var model = new PackageCreateEditViewModel
        {
            Id = package.Id,
            Name = package.Name,
            Destination = package.Destination,
            Country = package.Country,
            Description = package.Description,
            BasePrice = package.BasePrice,
            PackageType = package.PackageType,
            MinimumAge = package.MinimumAge,
            MaximumAge = package.MaximumAge,
            IsVisible = package.IsVisible,
            ImageUrl = package.ImageUrl,
            ImageUrl2 = package.ImageUrl2,
            ImageUrl3 = package.ImageUrl3
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PackageCreateEditViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var package = await _context.TravelPackages.FindAsync(id);
        if (package == null)
        {
            return NotFound();
        }

        package.Name = model.Name;
        package.Destination = model.Destination;
        package.Country = model.Country;
        package.Description = model.Description;
        package.BasePrice = model.BasePrice;
        package.PackageType = model.PackageType;
        package.MinimumAge = model.MinimumAge;
        package.MaximumAge = model.MaximumAge;
        package.IsVisible = model.IsVisible;
        package.ImageUrl = model.ImageUrl;
        package.ImageUrl2 = model.ImageUrl2;
        package.ImageUrl3 = model.ImageUrl3;
        package.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Package updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleVisibility(int id)
    {
        var package = await _context.TravelPackages.FindAsync(id);
        if (package == null)
        {
            return NotFound();
        }

        package.IsVisible = !package.IsVisible;
        await _context.SaveChangesAsync();

        TempData["Success"] = package.IsVisible ? "Package is now visible." : "Package is now hidden.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var package = await _context.TravelPackages
            .Include(p => p.DepartureOptions)
            .ThenInclude(d => d.Bookings)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (package == null)
        {
            return NotFound();
        }

        // Check for active bookings
        var hasActiveBookings = package.DepartureOptions
            .Any(d => d.Bookings.Any(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.PendingPayment));

        if (hasActiveBookings)
        {
            TempData["Error"] = "Cannot delete package with active bookings.";
            return RedirectToAction(nameof(Index));
        }

        _context.TravelPackages.Remove(package);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Package deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    // Departure Options Management
    public async Task<IActionResult> Departures(int packageId)
    {
        var package = await _context.TravelPackages
            .Include(p => p.DepartureOptions)
            .FirstOrDefaultAsync(p => p.Id == packageId);

        if (package == null)
        {
            return NotFound();
        }

        ViewBag.Package = package;
        return View(package.DepartureOptions.OrderBy(d => d.StartDate).ToList());
    }

    public async Task<IActionResult> CreateDeparture(int packageId)
    {
        var package = await _context.TravelPackages.FindAsync(packageId);
        if (package == null)
        {
            return NotFound();
        }

        ViewBag.PackageName = package.Name;
        return View(new DepartureCreateEditViewModel
        {
            TravelPackageId = packageId,
            StartDate = DateTime.UtcNow.AddDays(30),
            EndDate = DateTime.UtcNow.AddDays(37),
            LatestBookingDate = DateTime.UtcNow.AddDays(23),
            TotalRooms = 20,
            IsActive = true
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDeparture(DepartureCreateEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var package = await _context.TravelPackages.FindAsync(model.TravelPackageId);
            ViewBag.PackageName = package?.Name;
            return View(model);
        }

        var departure = new PackageDepartureOption
        {
            TravelPackageId = model.TravelPackageId,
            StartDate = model.StartDate,
            EndDate = model.EndDate,
            TotalRooms = model.TotalRooms,
            AvailableRooms = model.TotalRooms,
            PriceOverride = model.PriceOverride,
            LatestBookingDate = model.LatestBookingDate,
            CancellationDaysBeforeDeparture = model.CancellationDaysBeforeDeparture,
            IsActive = model.IsActive
        };

        _context.PackageDepartureOptions.Add(departure);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Departure option created successfully.";
        return RedirectToAction(nameof(Departures), new { packageId = model.TravelPackageId });
    }

    public async Task<IActionResult> EditDeparture(int id)
    {
        var departure = await _context.PackageDepartureOptions
            .Include(d => d.TravelPackage)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (departure == null)
        {
            return NotFound();
        }

        ViewBag.PackageName = departure.TravelPackage.Name;
        var model = new DepartureCreateEditViewModel
        {
            Id = departure.Id,
            TravelPackageId = departure.TravelPackageId,
            StartDate = departure.StartDate,
            EndDate = departure.EndDate,
            TotalRooms = departure.TotalRooms,
            PriceOverride = departure.PriceOverride,
            LatestBookingDate = departure.LatestBookingDate,
            CancellationDaysBeforeDeparture = departure.CancellationDaysBeforeDeparture,
            IsActive = departure.IsActive
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditDeparture(int id, DepartureCreateEditViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            var pkg = await _context.TravelPackages.FindAsync(model.TravelPackageId);
            ViewBag.PackageName = pkg?.Name;
            return View(model);
        }

        var departure = await _context.PackageDepartureOptions.FindAsync(id);
        if (departure == null)
        {
            return NotFound();
        }

        var roomsBooked = departure.TotalRooms - departure.AvailableRooms;
        
        departure.StartDate = model.StartDate;
        departure.EndDate = model.EndDate;
        departure.TotalRooms = model.TotalRooms;
        departure.AvailableRooms = model.TotalRooms - roomsBooked;
        departure.PriceOverride = model.PriceOverride;
        departure.LatestBookingDate = model.LatestBookingDate;
        departure.CancellationDaysBeforeDeparture = model.CancellationDaysBeforeDeparture;
        departure.IsActive = model.IsActive;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Departure option updated successfully.";
        return RedirectToAction(nameof(Departures), new { packageId = model.TravelPackageId });
    }
}
