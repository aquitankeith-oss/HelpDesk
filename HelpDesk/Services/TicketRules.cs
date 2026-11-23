using HelpDesk.Models;

namespace HelpDesk.Services;

public static class TicketRules
{
    /// <summary>True while work is still going on (not Resolved, Closed, or Cancelled).</summary>
    public static bool IsOpenForWork(int statusId) =>
        statusId is TicketStatusIds.New or TicketStatusIds.InProgress or TicketStatusIds.WaitingForUser;
}