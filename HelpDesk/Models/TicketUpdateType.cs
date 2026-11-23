namespace HelpDesk.Models;

/// <summary>
/// Kind of entry in a ticket's timeline. Stored as TINYINT UNSIGNED.
/// </summary>
public enum TicketUpdateType : byte
{
    Comment = 1,
    InternalNote = 2,
    StatusChange = 3,
    PriorityChange = 4,
    CategoryChange = 5,
    Assignment = 6,
    Resolution = 7
}