using HelpDesk.Models;

namespace HelpDesk.ViewModels;

/// <summary>Bootstrap badge colors. Badges always show text too, so color is never the only signal.</summary>
public static class BadgeStyles
{
    public static string Status(int statusId) => statusId switch
    {
        TicketStatusIds.New => "text-bg-primary",
        TicketStatusIds.InProgress => "text-bg-info",
        TicketStatusIds.WaitingForUser => "text-bg-warning",
        TicketStatusIds.Resolved => "text-bg-success",
        TicketStatusIds.Closed => "text-bg-secondary",
        TicketStatusIds.Cancelled => "text-bg-dark",
        _ => "text-bg-light"
    };

    public static string Priority(int level) => level switch
    {
        1 => "text-bg-danger",
        2 => "text-bg-warning",
        3 => "text-bg-primary",
        _ => "text-bg-secondary"
    };
}