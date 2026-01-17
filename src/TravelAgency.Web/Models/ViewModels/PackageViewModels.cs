using System.ComponentModel.DataAnnotations;

namespace TravelAgency.Web.Models.ViewModels;

public class PackageListViewModel
{
    public IEnumerable<PackageCardViewModel> Packages { get; set; } = new List<PackageCardViewModel>();
    public int TotalCount { get; set; }
    public PackageFilterViewModel Filters { get; set; } = new();
    public string? CurrentSort { get; set; }
    public int CurrentPage { get; set; } = 1;
    public int PageSize { get; set; } = 12;
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public class PackageCardViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public decimal BasePrice { get; set; }
    public decimal CurrentPrice { get; set; }
    public bool IsOnSale { get; set; }
    public decimal? DiscountPercentage { get; set; }
    public PackageType PackageType { get; set; }
    public string AgeRestriction { get; set; } = string.Empty;
    public int AvailableRooms { get; set; }
    public DateTime? NextDepartureDate { get; set; }
    public int DepartureCount { get; set; }
    public int? Duration { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
}

public class PackageFilterViewModel
{
    public string? SearchQuery { get; set; }
    public string? Destination { get; set; }
    public string? Country { get; set; }
    public PackageType? PackageType { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public DateTime? TravelDateFrom { get; set; }
    public DateTime? TravelDateTo { get; set; }
    public bool OnSaleOnly { get; set; }

    // Available filter options (populated from database)
    public IEnumerable<string> AvailableDestinations { get; set; } = new List<string>();
    public IEnumerable<string> AvailableCountries { get; set; } = new List<string>();
}

public class PackageDetailViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal BasePrice { get; set; }
    public decimal CurrentPrice { get; set; }
    public bool IsOnSale { get; set; }
    public decimal? DiscountPercentage { get; set; }
    public PackageType PackageType { get; set; }
    public string AgeRestriction { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public string? ImageUrl2 { get; set; }
    public string? ImageUrl3 { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public IEnumerable<DepartureOptionViewModel> DepartureOptions { get; set; } = new List<DepartureOptionViewModel>();
    public IEnumerable<ReviewViewModel> Reviews { get; set; } = new List<ReviewViewModel>();
}

public class DepartureOptionViewModel
{
    public int Id { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int Duration { get; set; }
    public int AvailableRooms { get; set; }
    public int TotalRooms { get; set; }
    public decimal Price { get; set; }
    public bool IsBookable { get; set; }
    public bool IsSoldOut { get; set; }
    public DateTime LatestBookingDate { get; set; }
    public int WaitingListCount { get; set; }
}

public class ReviewViewModel
{
    public int Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
