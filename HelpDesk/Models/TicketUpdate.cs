using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Models;

[Table("TicketUpdates")]
[Index(nameof(TicketId), nameof(CreatedAt), Name = "IX_Updates_Ticket")]
[Index(nameof(AuthorId), Name = "IX_Updates_Author")]
public class TicketUpdate
{
    [Key]
    public int UpdateId { get; set; }

    public int TicketId { get; set; }

    [Display(Name = "Author")]
    public int AuthorId { get; set; }

    [EnumDataType(typeof(TicketUpdateType), ErrorMessage = "Invalid update type.")]
    [Display(Name = "Type")]
    public TicketUpdateType UpdateType { get; set; } = TicketUpdateType.Comment;

    [StringLength(4000, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Column(TypeName = "text")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Message")]
    public string? Message { get; set; }

    [Range(TicketStatusIds.New, TicketStatusIds.Cancelled, ErrorMessage = "Invalid status.")]
    [Display(Name = "Previous Status")]
    public int? OldStatusId { get; set; }

    [Range(TicketStatusIds.New, TicketStatusIds.Cancelled, ErrorMessage = "Invalid status.")]
    [Display(Name = "New Status")]
    public int? NewStatusId { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "Posted")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Derived (not a column): internal notes are hidden from requesters
    [NotMapped]
    public bool IsInternal => UpdateType == TicketUpdateType.InternalNote;

    // Relationships
    [ForeignKey(nameof(TicketId))]
    public SupportTicket Ticket { get; set; } = null!;

    [ForeignKey(nameof(AuthorId))]
    public ApplicationUser Author { get; set; } = null!;

    [ForeignKey(nameof(OldStatusId))]
    public TicketStatus? OldStatus { get; set; }

    [ForeignKey(nameof(NewStatusId))]
    public TicketStatus? NewStatus { get; set; }
    public TicketResolution? ResolutionDetail { get; set; }
}