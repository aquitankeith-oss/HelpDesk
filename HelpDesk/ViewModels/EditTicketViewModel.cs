namespace HelpDesk.ViewModels;

// Same fields and rules as creating a ticket, plus the ID of the ticket being edited.
public class EditTicketViewModel : CreateTicketViewModel
{
    public int TicketId { get; set; }
}