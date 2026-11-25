using HelpDesk.Models;

namespace HelpDesk.Services;

public static class TicketRules
{
    /// <summary>True while work is still going on (not Resolved, Closed, or Cancelled).</summary>
    public static bool IsOpenForWork(int statusId) =>
        statusId is TicketStatusIds.New or TicketStatusIds.InProgress or TicketStatusIds.WaitingForUser;

    /// <summary>
    /// The only manual status moves a technician can make. Everything else happens through a
    /// dedicated action: Claim (New to In Progress), Resolve, Confirm, Reopen, Close.
    /// </summary>
    public static bool IsAllowedStaffStatusChange(int fromStatusId, int toStatusId) =>
        (fromStatusId == TicketStatusIds.InProgress && toStatusId == TicketStatusIds.WaitingForUser) ||
        (fromStatusId == TicketStatusIds.WaitingForUser && toStatusId == TicketStatusIds.InProgress);
}