using TravelAgency.Web.Models;

namespace TravelAgency.Web.Services;

public interface IWaitingListService
{
    Task<(bool Success, string Message, int? Position)> JoinWaitingListAsync(string userId, int departureOptionId);
    Task<(bool Success, string Message)> LeaveWaitingListAsync(string userId, int departureOptionId);
    Task NotifyNextInLineAsync(int departureOptionId);
    Task<WaitingListEntry?> GetUserWaitingListEntryAsync(string userId, int departureOptionId);
    Task<IEnumerable<WaitingListEntry>> GetUserWaitingListEntriesAsync(string userId);
    Task<int> GetWaitingCountAsync(int departureOptionId);
    Task<string> GetEstimatedWaitTimeAsync(int departureOptionId, int position);
    Task<bool> IsUsersTurnAsync(string userId, int departureOptionId);
    Task ExpireOldInvitationsAsync();
}
