using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TravelAgency.Web.Data;
using TravelAgency.Web.Models;
using TravelAgency.Web.Models.ViewModels;

namespace TravelAgency.Web.Areas.Admin.Controllers;

public class DashboardController : AdminBaseController
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var totalPackages = await _context.TravelPackages.CountAsync();
        var activePackages = await _context.TravelPackages.CountAsync(p => p.IsVisible);
        var totalUsers = await _userManager.Users.CountAsync();
        var totalBookings = await _context.Bookings.CountAsync();
        var pendingBookings = await _context.Bookings.CountAsync(b => b.Status == BookingStatus.PendingPayment);
        var totalRevenue = await _context.Bookings
            .Where(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Completed)
            .SumAsync(b => b.PricePaid);

        var recentBookings = await _context.Bookings
            .Include(b => b.User)
            .Include(b => b.DepartureOption)
            .ThenInclude(d => d.TravelPackage)
            .OrderByDescending(b => b.CreatedAt)
            .Take(10)
            .Select(b => new RecentBookingViewModel
            {
                Id = b.Id,
                UserName = b.User.FirstName + " " + b.User.LastName,
                PackageName = b.DepartureOption.TravelPackage.Name,
                Amount = b.TotalPrice,
                Status = b.Status,
                CreatedAt = b.CreatedAt
            })
            .ToListAsync();

        var viewModel = new AdminDashboardViewModel
        {
            TotalPackages = totalPackages,
            ActivePackages = activePackages,
            TotalUsers = totalUsers,
            TotalBookings = totalBookings,
            PendingBookings = pendingBookings,
            TotalRevenue = totalRevenue,
            RecentBookings = recentBookings
        };

        return View(viewModel);
    }
}
