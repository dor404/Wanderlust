namespace TravelAgency.Web.Models.ViewModels;

public class HomeViewModel
{
    public int TotalTripsCount { get; set; }
    public IEnumerable<PackageCardViewModel> FeaturedPackages { get; set; } = new List<PackageCardViewModel>();
    public IEnumerable<PackageCardViewModel> OnSalePackages { get; set; } = new List<PackageCardViewModel>();
    public IEnumerable<ServiceReviewViewModel> ServiceReviews { get; set; } = new List<ServiceReviewViewModel>();
}

public class ServiceReviewViewModel
{
    public int Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class CreateReviewViewModel
{
    public int? TravelPackageId { get; set; }
    public bool IsServiceReview { get; set; }
    public string? PackageName { get; set; }

    public int Rating { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    public string? Message { get; set; }
}
