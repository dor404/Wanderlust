using TravelAgency.Web.Models;

namespace TravelAgency.Web.Services;

public interface IPdfService
{
    Task<byte[]> GenerateItineraryAsync(Booking booking);
}
