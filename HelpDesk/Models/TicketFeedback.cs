using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HelpDesk.Models;

[Table("TicketFeedback")]
public class TicketFeedback
{
    // Primary key AND foreign key: at most one rating per ticket
    [Key, ForeignKey(nameof(Ticket))]
    public int TicketId { get; set; }

    [Range(1, 5, ErrorMessage = "{0} must be between {1} and {2} stars.")]
    [Display(Name = "Rating")]
    public byte Rating { get; set; }

    [StringLength(500, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Comment")]
    public string? Comment { get; set; }

    public int SubmittedById { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "Submitted")]
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

    // Relationships
    public SupportTicket Ticket { get; set; } = null!;

    [ForeignKey(nameof(SubmittedById))]
    public ApplicationUser SubmittedBy { get; set; } = null!;
}