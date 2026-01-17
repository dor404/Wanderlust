using TravelAgency.Web.Models;

namespace TravelAgency.Web.Services;

public interface IEmailService
{
    Task SendBookingConfirmationAsync(Booking booking);
    Task SendBookingCancellationAsync(Booking booking, decimal refundAmount);
    Task SendWaitingListInvitationAsync(WaitingListEntry entry, PackageDepartureOption departure);
    Task SendDepartureReminderAsync(Booking booking);
    Task SendGenericEmailAsync(string toEmail, string subject, string body);
    Task SendPasswordResetAsync(string toEmail, string resetLink);
}
