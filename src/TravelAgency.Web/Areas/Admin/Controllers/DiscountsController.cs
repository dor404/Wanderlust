using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TravelAgency.Web.Data;
using TravelAgency.Web.Models;
using TravelAgency.Web.Models.ViewModels;

namespace TravelAgency.Web.Areas.Admin.Controllers;

public class DiscountsController : AdminBaseController
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<DiscountsController> _logger;

    public DiscountsController(ApplicationDbContext context, ILogger<DiscountsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var discounts = await _context.DiscountRules
            .Include(d => d.TravelPackage)
            .OrderByDescending(d => d.StartDate)
            .ToListAsync();

        return View(discounts);
    }

    public async Task<IActionResult> Create()
    {
        await PopulatePackagesDropdown();
        return View(new DiscountCreateEditViewModel
        {
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7),
            IsActive = true
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DiscountCreateEditViewModel model)
    {
        // Validate max 7 days duration
        var duration = (model.EndDate - model.StartDate).TotalDays;
        if (duration > 7)
        {
            ModelState.AddModelError("EndDate", "Discount duration cannot exceed 7 days.");
        }

        if (!ModelState.IsValid)
        {
            await PopulatePackagesDropdown(model.TravelPackageId);
            return View(model);
        }

        var discount = new DiscountRule
        {
            TravelPackageId = model.TravelPackageId,
            Name = model.Name,
            DiscountPercent = model.DiscountPercent,
            StartDate = model.StartDate,
            EndDate = model.EndDate,
            IsActive = model.IsActive
        };

        _context.DiscountRules.Add(discount);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Discount created successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var discount = await _context.DiscountRules
            .Include(d => d.TravelPackage)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (discount == null)
        {
            return NotFound();
        }

        await PopulatePackagesDropdown(discount.TravelPackageId);

        var model = new DiscountCreateEditViewModel
        {
            Id = discount.Id,
            TravelPackageId = discount.TravelPackageId,
            Name = discount.Name,
            DiscountPercent = discount.DiscountPercent,
            StartDate = discount.StartDate,
            EndDate = discount.EndDate,
            IsActive = discount.IsActive,
            PackageName = discount.TravelPackage.Name
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DiscountCreateEditViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        var duration = (model.EndDate - model.StartDate).TotalDays;
        if (duration > 7)
        {
            ModelState.AddModelError("EndDate", "Discount duration cannot exceed 7 days.");
        }

        if (!ModelState.IsValid)
        {
            await PopulatePackagesDropdown(model.TravelPackageId);
            return View(model);
        }

        var discount = await _context.DiscountRules.FindAsync(id);
        if (discount == null)
        {
            return NotFound();
        }

        discount.TravelPackageId = model.TravelPackageId;
        discount.Name = model.Name;
        discount.DiscountPercent = model.DiscountPercent;
        discount.StartDate = model.StartDate;
        discount.EndDate = model.EndDate;
        discount.IsActive = model.IsActive;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Discount updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var discount = await _context.DiscountRules.FindAsync(id);
        if (discount == null)
        {
            return NotFound();
        }

        _context.DiscountRules.Remove(discount);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Discount deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var discount = await _context.DiscountRules.FindAsync(id);
        if (discount == null)
        {
            return NotFound();
        }

        discount.IsActive = !discount.IsActive;
        await _context.SaveChangesAsync();

        TempData["Success"] = discount.IsActive ? "Discount activated." : "Discount deactivated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulatePackagesDropdown(int? selectedId = null)
    {
        var packages = await _context.TravelPackages
            .Where(p => p.IsVisible)
            .OrderBy(p => p.Name)
            .Select(p => new { p.Id, p.Name })
            .ToListAsync();

        ViewBag.Packages = new SelectList(packages, "Id", "Name", selectedId);
    }
}
