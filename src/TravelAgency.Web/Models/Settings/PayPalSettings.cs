namespace TravelAgency.Web.Models;

public class PayPalSettings
{
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string Mode { get; set; } = "sandbox"; // "sandbox" or "live"
    public string Currency { get; set; } = "USD";
    public string? ReturnUrl { get; set; }
    public string? CancelUrl { get; set; }
}
