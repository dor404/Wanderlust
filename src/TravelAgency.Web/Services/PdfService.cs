using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;
using iText.Kernel.Colors;
using iText.Kernel.Font;
using iText.IO.Font.Constants;
using TravelAgency.Web.Models;

namespace TravelAgency.Web.Services;

public class PdfService : IPdfService
{
    private readonly ILogger<PdfService> _logger;

    public PdfService(ILogger<PdfService> logger)
    {
        _logger = logger;
    }

    public async Task<byte[]> GenerateItineraryAsync(Booking booking)
    {
        using var memoryStream = new MemoryStream();
        using var writer = new PdfWriter(memoryStream);
        using var pdf = new PdfDocument(writer);
        using var document = new Document(pdf);

        var boldFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);
        var regularFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

        // Header
        var header = new Paragraph("WANDERLUST TRAVEL AGENCY")
            .SetFont(boldFont)
            .SetFontSize(24)
            .SetFontColor(ColorConstants.DARK_GRAY)
            .SetTextAlignment(TextAlignment.CENTER);
        document.Add(header);

        var subtitle = new Paragraph("Your Travel Itinerary")
            .SetFont(regularFont)
            .SetFontSize(14)
            .SetFontColor(ColorConstants.GRAY)
            .SetTextAlignment(TextAlignment.CENTER)
            .SetMarginBottom(30);
        document.Add(subtitle);

        // Booking Reference
        document.Add(new Paragraph($"Booking Reference: #{booking.Id:D6}")
            .SetFont(boldFont)
            .SetFontSize(12));

        document.Add(new Paragraph($"Booking Date: {booking.CreatedAt:MMMM dd, yyyy}")
            .SetFont(regularFont)
            .SetFontSize(10)
            .SetMarginBottom(20));

        // Trip Details Section
        document.Add(new Paragraph("TRIP DETAILS")
            .SetFont(boldFont)
            .SetFontSize(14)
            .SetFontColor(new DeviceRgb(52, 73, 94))
            .SetMarginTop(10));

        var tripTable = new Table(2).UseAllAvailableWidth();
        tripTable.AddCell(CreateCell("Destination:", boldFont));
        tripTable.AddCell(CreateCell($"{booking.DepartureOption.TravelPackage.Destination}, {booking.DepartureOption.TravelPackage.Country}", regularFont));
        tripTable.AddCell(CreateCell("Package:", boldFont));
        tripTable.AddCell(CreateCell(booking.DepartureOption.TravelPackage.Name, regularFont));
        tripTable.AddCell(CreateCell("Category:", boldFont));
        tripTable.AddCell(CreateCell(booking.DepartureOption.TravelPackage.PackageType.ToString(), regularFont));
        tripTable.AddCell(CreateCell("Departure:", boldFont));
        tripTable.AddCell(CreateCell(booking.DepartureOption.StartDate.ToString("dddd, MMMM dd, yyyy"), regularFont));
        tripTable.AddCell(CreateCell("Return:", boldFont));
        tripTable.AddCell(CreateCell(booking.DepartureOption.EndDate.ToString("dddd, MMMM dd, yyyy"), regularFont));
        tripTable.AddCell(CreateCell("Duration:", boldFont));
        tripTable.AddCell(CreateCell($"{booking.DepartureOption.Duration} days", regularFont));
        document.Add(tripTable);

        // Guest Details Section
        document.Add(new Paragraph("GUEST DETAILS")
            .SetFont(boldFont)
            .SetFontSize(14)
            .SetFontColor(new DeviceRgb(52, 73, 94))
            .SetMarginTop(20));

        var guestTable = new Table(2).UseAllAvailableWidth();
        guestTable.AddCell(CreateCell("Name:", boldFont));
        guestTable.AddCell(CreateCell(booking.User.FullName, regularFont));
        guestTable.AddCell(CreateCell("Email:", boldFont));
        guestTable.AddCell(CreateCell(booking.User.Email ?? "", regularFont));
        guestTable.AddCell(CreateCell("Rooms Booked:", boldFont));
        guestTable.AddCell(CreateCell(booking.RoomsBooked.ToString(), regularFont));
        guestTable.AddCell(CreateCell("Number of Guests:", boldFont));
        guestTable.AddCell(CreateCell(booking.NumberOfGuests.ToString(), regularFont));
        document.Add(guestTable);

        // Payment Details Section
        document.Add(new Paragraph("PAYMENT DETAILS")
            .SetFont(boldFont)
            .SetFontSize(14)
            .SetFontColor(new DeviceRgb(52, 73, 94))
            .SetMarginTop(20));

        var paymentTable = new Table(2).UseAllAvailableWidth();
        paymentTable.AddCell(CreateCell("Total Amount:", boldFont));
        paymentTable.AddCell(CreateCell($"${booking.TotalPrice:N2}", regularFont));
        paymentTable.AddCell(CreateCell("Amount Paid:", boldFont));
        paymentTable.AddCell(CreateCell($"${booking.PricePaid:N2}", regularFont));
        paymentTable.AddCell(CreateCell("Payment Status:", boldFont));
        paymentTable.AddCell(CreateCell(booking.Status == BookingStatus.Confirmed ? "PAID" : booking.Status.ToString(), regularFont));
        document.Add(paymentTable);

        // Special Requests
        if (!string.IsNullOrEmpty(booking.SpecialRequests))
        {
            document.Add(new Paragraph("SPECIAL REQUESTS")
                .SetFont(boldFont)
                .SetFontSize(14)
                .SetFontColor(new DeviceRgb(52, 73, 94))
                .SetMarginTop(20));
            document.Add(new Paragraph(booking.SpecialRequests)
                .SetFont(regularFont)
                .SetFontSize(10));
        }

        // Trip Description
        document.Add(new Paragraph("ABOUT YOUR TRIP")
            .SetFont(boldFont)
            .SetFontSize(14)
            .SetFontColor(new DeviceRgb(52, 73, 94))
            .SetMarginTop(20));
        document.Add(new Paragraph(booking.DepartureOption.TravelPackage.Description)
            .SetFont(regularFont)
            .SetFontSize(10));

        // Important Information
        document.Add(new Paragraph("IMPORTANT INFORMATION")
            .SetFont(boldFont)
            .SetFontSize(14)
            .SetFontColor(new DeviceRgb(52, 73, 94))
            .SetMarginTop(20));

        var infoList = new List()
            .SetFont(regularFont)
            .SetFontSize(10);
        infoList.Add(new ListItem("Please arrive at the airport at least 3 hours before departure."));
        infoList.Add(new ListItem("Ensure your passport is valid for at least 6 months beyond your travel dates."));
        infoList.Add(new ListItem("Check visa requirements for your destination country."));
        infoList.Add(new ListItem($"Cancellation deadline: {booking.DepartureOption.CancellationDeadline:MMMM dd, yyyy}"));
        document.Add(infoList);

        // Footer
        document.Add(new Paragraph("Thank you for choosing Wanderlust Travel Agency!")
            .SetFont(regularFont)
            .SetFontSize(10)
            .SetFontColor(ColorConstants.GRAY)
            .SetTextAlignment(TextAlignment.CENTER)
            .SetMarginTop(40));

        document.Add(new Paragraph("Contact: support@wanderlust-travel.com | +1 (555) 123-4567")
            .SetFont(regularFont)
            .SetFontSize(8)
            .SetFontColor(ColorConstants.GRAY)
            .SetTextAlignment(TextAlignment.CENTER));

        document.Close();

        _logger.LogInformation("Generated itinerary PDF for booking {BookingId}", booking.Id);

        return await Task.FromResult(memoryStream.ToArray());
    }

    private Cell CreateCell(string content, PdfFont font)
    {
        return new Cell()
            .Add(new Paragraph(content).SetFont(font).SetFontSize(10))
            .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
            .SetPadding(5);
    }
}
