using HelpDesk.Models;

namespace HelpDesk.ViewModels;

/// <summary>Bootstrap badge colors. Badges always show text too, so color is never the only signal.</summary>
public static class BadgeStyles
{
    public static string Status(int statusId) => statusId switch
    {
        TicketStatusIds.New => "hd-unified-ticket-badge text-bg-primary",
        TicketStatusIds.InProgress => "hd-unified-ticket-badge text-bg-info",
        TicketStatusIds.WaitingForUser => "hd-unified-ticket-badge text-bg-warning",
        TicketStatusIds.Resolved => "hd-unified-ticket-badge text-bg-success",
        TicketStatusIds.Closed => "hd-unified-ticket-badge text-bg-secondary",
        TicketStatusIds.Cancelled => "hd-unified-ticket-badge text-bg-dark",
        _ => "hd-unified-ticket-badge text-bg-light"
    };

    public static string Priority(int level) => level switch
    {
        1 => "hd-unified-ticket-badge text-bg-danger",
        2 => "hd-unified-ticket-badge text-bg-warning",
        3 => "hd-unified-ticket-badge text-bg-primary",
        _ => "hd-unified-ticket-badge text-bg-secondary"
    };
}