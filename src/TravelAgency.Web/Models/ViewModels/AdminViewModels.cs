using System.ComponentModel.DataAnnotations;

namespace TravelAgency.Web.Models.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalPackages { get; set; }
    public int ActivePackages { get; set; }
    public int TotalUsers { get; set; }
    public int TotalBookings { get; set; }
    public int PendingBookings { get; set; }
    public decimal TotalRevenue { get; set; }
    public IEnumerable<RecentBookingViewModel> RecentBookings { get; set; } = new List<RecentBookingViewModel>();
}

public class RecentBookingViewModel
{
    public int Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string PackageName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public BookingStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PackageCreateEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Package name is required")]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Destination is required")]
    [StringLength(200)]
    public string Destination { get; set; } = string.Empty;

    [Required(ErrorMessage = "Country is required")]
    [StringLength(100)]
    public string Country { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Base price is required")]
    [Range(0.01, 999999.99, ErrorMessage = "Price must be between 0.01 and 999,999.99")]
    public decimal BasePrice { get; set; }

    [Required]
    public PackageType PackageType { get; set; }

    [Range(0, 120)]
    public int? MinimumAge { get; set; }

    [Range(0, 120)]
    public int? MaximumAge { get; set; }

    public bool IsVisible { get; set; } = true;

    [StringLength(500)]
    [Url(ErrorMessage = "Invalid URL format")]
    public string? ImageUrl { get; set; }

    [StringLength(500)]
    [Url]
    public string? ImageUrl2 { get; set; }

    [StringLength(500)]
    [Url]
    public string? ImageUrl3 { get; set; }
}

public class DepartureCreateEditViewModel
{
    public int Id { get; set; }

    public int TravelPackageId { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime StartDate { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime EndDate { get; set; }

    [Required]
    [Range(1, 1000)]
    public int TotalRooms { get; set; }

    [Range(0, 999999.99)]
    public decimal? PriceOverride { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime LatestBookingDate { get; set; }

    [Range(0, 365)]
    public int CancellationDaysBeforeDeparture { get; set; } = 14;

    public bool IsActive { get; set; } = true;
}

public class DiscountCreateEditViewModel
{
    public int Id { get; set; }

    public int TravelPackageId { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Range(0.01, 100, ErrorMessage = "Discount must be between 0.01% and 100%")]
    public decimal DiscountPercent { get; set; }

    [Required]
    [DataType(DataType.DateTime)]
    public DateTime StartDate { get; set; }

    [Required]
    [DataType(DataType.DateTime)]
    public DateTime EndDate { get; set; }

    public bool IsActive { get; set; } = true;

    public string? PackageName { get; set; }
}

public class UserManagementViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public int BookingsCount { get; set; }
    public IEnumerable<string> Roles { get; set; } = new List<string>();
}

public class UserCreateViewModel
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 6)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare("Password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public bool IsAdmin { get; set; }
}

public class BusinessRulesViewModel
{
    public int MaxActiveBookingsPerUser { get; set; }
    public int DefaultCancellationDaysBeforeDeparture { get; set; }
    public int WaitingListInvitationExpiryHours { get; set; }
    public int ReminderDaysBeforeDeparture { get; set; }
}
