namespace TravelAgency.Web.Models.ViewModels;

public class CartItem
{
    public int DepartureOptionId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int Duration { get; set; }
    public decimal PricePerPerson { get; set; }
    public int RoomsToBook { get; set; } = 1;
    public int NumberOfGuests { get; set; } = 1;
    public decimal TotalPrice => PricePerPerson * RoomsToBook;
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}

public class ShoppingCartViewModel
{
    public List<CartItem> Items { get; set; } = new();
    public decimal Subtotal => Items.Sum(i => i.TotalPrice);
    public int ItemCount => Items.Count;
    public bool IsEmpty => Items.Count == 0;
}

public class AddToCartRequest
{
    public int DepartureOptionId { get; set; }
    public int RoomsToBook { get; set; } = 1;
    public int NumberOfGuests { get; set; } = 1;
}
