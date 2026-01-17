using System.ComponentModel.DataAnnotations;

namespace TravelAgency.Web.Models.ViewModels;

public class PaymentViewModel
{
    public int BookingId { get; set; }
    public BookingConfirmationViewModel BookingDetails { get; set; } = new();

    // Card fields are optional - only required when SelectedProvider is Simulated (credit card)
    [StringLength(100)]
    [Display(Name = "Cardholder Name")]
    public string? CardholderName { get; set; }

    [CreditCard(ErrorMessage = "Invalid card number")]
    [Display(Name = "Card Number")]
    public string? CardNumber { get; set; }

    [Range(1, 12, ErrorMessage = "Invalid month")]
    [Display(Name = "Expiry Month")]
    public int? ExpiryMonth { get; set; }

    [Range(2024, 2050, ErrorMessage = "Invalid year")]
    [Display(Name = "Expiry Year")]
    public int? ExpiryYear { get; set; }

    [StringLength(4, MinimumLength = 3, ErrorMessage = "CVV must be 3-4 digits")]
    [RegularExpression(@"^\d{3,4}$", ErrorMessage = "CVV must be numeric")]
    [Display(Name = "CVV")]
    public string? CVV { get; set; }

    public PaymentProvider SelectedProvider { get; set; } = PaymentProvider.Simulated;
}

public class PaymentResultViewModel
{
    public bool IsSuccess { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? TransactionId { get; set; }
    public int BookingId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public decimal AmountPaid { get; set; }
    public PaymentProvider Provider { get; set; }
}

public class DirectPurchaseViewModel
{
    public int DepartureOptionId { get; set; }
    public PackageCardViewModel Package { get; set; } = new();
    public DepartureOptionViewModel DepartureOption { get; set; } = new();

    [Range(1, 10)]
    public int RoomsToBook { get; set; } = 1;

    [Range(1, 50)]
    public int NumberOfGuests { get; set; } = 1;

    [StringLength(1000)]
    public string? SpecialRequests { get; set; }

    // Payment fields
    [Required(ErrorMessage = "Cardholder name is required")]
    [StringLength(100)]
    public string CardholderName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Card number is required")]
    [CreditCard]
    public string CardNumber { get; set; } = string.Empty;

    [Required]
    [Range(1, 12)]
    public int ExpiryMonth { get; set; }

    [Required]
    [Range(2024, 2050)]
    public int ExpiryYear { get; set; }

    [Required]
    [StringLength(4, MinimumLength = 3)]
    public string CVV { get; set; } = string.Empty;

    public PaymentProvider SelectedProvider { get; set; } = PaymentProvider.Simulated;

    public decimal TotalPrice { get; set; }
}
