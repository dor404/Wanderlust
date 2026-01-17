using System.Net;
using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using TravelAgency.Web.Data;
using TravelAgency.Web.Models;

namespace TravelAgency.Web.Services;

public class EmailService : IEmailService
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;

    public EmailService(
        ApplicationDbContext context,
        IConfiguration configuration,
        ILogger<EmailService> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendBookingConfirmationAsync(Booking booking)
    {
        var subject = $"Booking Confirmed - {booking.DepartureOption.TravelPackage.Name}";
        var body = $@"
Dear {booking.User.FirstName},

Your booking has been confirmed!

Booking Details:
- Trip: {booking.DepartureOption.TravelPackage.Name}
- Destination: {booking.DepartureOption.TravelPackage.Destination}, {booking.DepartureOption.TravelPackage.Country}
- Departure Date: {booking.DepartureOption.StartDate:MMMM dd, yyyy}
- Return Date: {booking.DepartureOption.EndDate:MMMM dd, yyyy}
- Rooms: {booking.RoomsBooked}
- Guests: {booking.NumberOfGuests}
- Total Paid: ${booking.PricePaid:N2}

Booking Reference: #{booking.Id:D6}

You can download your itinerary from your dashboard.

Thank you for choosing Wanderlust Travel Agency!

Best regards,
The Wanderlust Team
";

        await SendGenericEmailAsync(booking.User.Email!, subject, body);
    }

    public async Task SendBookingCancellationAsync(Booking booking, decimal refundAmount)
    {
        var subject = $"Booking Cancelled - {booking.DepartureOption.TravelPackage.Name}";
        var body = $@"
Dear {booking.User.FirstName},

Your booking has been cancelled as requested.

Cancelled Booking:
- Trip: {booking.DepartureOption.TravelPackage.Name}
- Departure Date: {booking.DepartureOption.StartDate:MMMM dd, yyyy}
- Booking Reference: #{booking.Id:D6}

{(refundAmount > 0 ? $"Refund Amount: ${refundAmount:N2}\nYour refund will be processed within 5-7 business days." : "")}

We hope to see you on a future adventure!

Best regards,
The Wanderlust Team
";

        await SendGenericEmailAsync(booking.User.Email!, subject, body);
    }

    public async Task SendWaitingListInvitationAsync(WaitingListEntry entry, PackageDepartureOption departure)
    {
        var subject = $"Your Turn to Book - {departure.TravelPackage.Name}";
        var body = $@"
Dear {entry.User.FirstName},

Great news! A spot has become available for the trip you were waiting for!

Trip Details:
- Trip: {departure.TravelPackage.Name}
- Destination: {departure.TravelPackage.Destination}, {departure.TravelPackage.Country}
- Departure Date: {departure.StartDate:MMMM dd, yyyy}
- Price: ${departure.EffectivePrice:N2}

IMPORTANT: You have until {entry.ExpiresAt:MMMM dd, yyyy 'at' HH:mm} UTC to complete your booking.
After this time, your spot will be offered to the next person on the waiting list.

Log in to your dashboard now to complete your booking!

Best regards,
The Wanderlust Team
";

        await SendGenericEmailAsync(entry.User.Email!, subject, body);
    }

    public async Task SendDepartureReminderAsync(Booking booking)
    {
        var daysUntil = (booking.DepartureOption.StartDate - DateTime.UtcNow).Days;
        var subject = $"Your Trip is {daysUntil} Days Away - {booking.DepartureOption.TravelPackage.Name}";
        var body = $@"
Dear {booking.User.FirstName},

Your adventure is almost here! Your trip to {booking.DepartureOption.TravelPackage.Destination} is just {daysUntil} days away.

Trip Details:
- Trip: {booking.DepartureOption.TravelPackage.Name}
- Departure Date: {booking.DepartureOption.StartDate:MMMM dd, yyyy}
- Return Date: {booking.DepartureOption.EndDate:MMMM dd, yyyy}
- Booking Reference: #{booking.Id:D6}

Checklist before you go:
✓ Valid passport (check expiry date)
✓ Travel insurance
✓ Download your itinerary
✓ Pack appropriately for the destination

Have a wonderful trip!

Best regards,
The Wanderlust Team
";

        await SendGenericEmailAsync(booking.User.Email!, subject, body);
    }

    public async Task SendPasswordResetAsync(string toEmail, string resetLink)
    {
        var subject = "Reset Your Password - Wanderlust Travel";
        var body = $@"
Hello,

You recently requested to reset your password for your Wanderlust Travel account.

Click the link below to reset your password:
{resetLink}

This link will expire in 24 hours.

If you did not request a password reset, please ignore this email or contact support if you have concerns.

Best regards,
The Wanderlust Team
";

        await SendGenericEmailAsync(toEmail, subject, body);
    }

    public async Task SendGenericEmailAsync(string toEmail, string subject, string body)
    {
        var usePickupDirectory = _configuration.GetValue<bool>("Email:UsePickupDirectory", true);

        // Log to database for dev mode
        var emailLog = new EmailLog
        {
            ToAddress = toEmail,
            Subject = subject,
            Body = body,
            IsSent = false
        };

        _context.EmailLogs.Add(emailLog);
        await _context.SaveChangesAsync();

        if (usePickupDirectory)
        {
            // Write to pickup directory for testing
            var pickupDir = _configuration.GetValue<string>("Email:PickupDirectoryLocation") ?? "C:\\Temp\\Emails";
            
            try
            {
                Directory.CreateDirectory(pickupDir);
                var fileName = $"{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}.eml";
                var filePath = Path.Combine(pickupDir, fileName);

                var emlContent = $@"From: {_configuration.GetValue<string>("Email:FromAddress", "noreply@travelagency.com")}
To: {toEmail}
Subject: {subject}
Date: {DateTime.UtcNow:R}
MIME-Version: 1.0
Content-Type: text/plain; charset=utf-8

{body}";

                await File.WriteAllTextAsync(filePath, emlContent);
                
                emailLog.IsSent = true;
                emailLog.SentAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                _logger.LogInformation("Email saved to {FilePath}", filePath);
            }
            catch (Exception ex)
            {
                emailLog.ErrorMessage = ex.Message;
                await _context.SaveChangesAsync();
                _logger.LogError(ex, "Failed to save email to pickup directory");
            }
        }
        else
        {
            // Send via SMTP
            try
            {
                var smtpServer = _configuration.GetValue<string>("Email:SmtpServer") ?? "smtp.gmail.com";
                var smtpPort = _configuration.GetValue<int>("Email:SmtpPort", 587);
                var smtpUsername = _configuration.GetValue<string>("Email:SmtpUsername");
                var smtpPassword = _configuration.GetValue<string>("Email:SmtpPassword");
                var fromAddress = _configuration.GetValue<string>("Email:FromAddress") ?? "noreply@travelagency.com";
                var fromName = _configuration.GetValue<string>("Email:FromName") ?? "Wanderlust Travel Agency";
                var enableSsl = _configuration.GetValue<bool>("Email:EnableSsl", true);

                using var smtpClient = new SmtpClient(smtpServer, smtpPort)
                {
                    Credentials = new NetworkCredential(smtpUsername, smtpPassword),
                    EnableSsl = enableSsl
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(fromAddress, fromName),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = false
                };
                mailMessage.To.Add(toEmail);

                await smtpClient.SendMailAsync(mailMessage);

                emailLog.IsSent = true;
                emailLog.SentAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                _logger.LogInformation("Email sent successfully to {Email}: {Subject}", toEmail, subject);
            }
            catch (Exception ex)
            {
                emailLog.ErrorMessage = ex.Message;
                await _context.SaveChangesAsync();
                _logger.LogError(ex, "Failed to send email to {Email}", toEmail);
                throw; // Re-throw so caller knows it failed
            }
        }
    }
}
