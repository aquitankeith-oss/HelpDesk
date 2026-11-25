using HelpDesk.Data;
using HelpDesk.Models;

namespace HelpDesk.Services;

internal static class TicketLifecycle
{
    /// <summary>
    /// Closes a resolved ticket: writes the timeline row, sets ClosedAt, and ends the active assignment.
    /// Changes are only staged. The caller saves.
    /// </summary>
    public static void Close(
        ApplicationDbContext db, SupportTicket ticket, TicketAssignment? activeAssignment, int authorId, string message)
    {
        var now = DateTime.UtcNow;

        db.TicketUpdates.Add(new TicketUpdate
        {
            TicketId = ticket.TicketId,
            AuthorId = authorId,
            UpdateType = TicketUpdateType.StatusChange,
            Message = message,
            OldStatusId = ticket.StatusId,
            NewStatusId = TicketStatusIds.Closed,
            CreatedAt = now
        });

        ticket.StatusId = TicketStatusIds.Closed;
        ticket.ClosedAt = now;
        ticket.UpdatedAt = now;

        if (activeAssignment is not null)
        {
            activeAssignment.UnassignedAt = now;
        }
    }
}