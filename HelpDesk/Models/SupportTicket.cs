using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Models;

[Table("SupportTickets")]
[Index(nameof(RequesterId), nameof(IsDeleted), nameof(CreatedAt), Name = "IX_Tickets_Requester")]
[Index(nameof(StatusId), nameof(IsDeleted), nameof(CreatedAt), Name = "IX_Tickets_Status")]
public class SupportTicket
{
    [Key]
    [Display(Name = "Ticket ID")]
    public int TicketId { get; set; }

    [Required(ErrorMessage = "Please enter a title.")]
    [StringLength(150, MinimumLength = 5, ErrorMessage = "{0} must be between {2} and {1} characters.")]
    [Display(Name = "Title")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please describe the problem.")]
    [StringLength(4000, MinimumLength = 10, ErrorMessage = "{0} must be between {2} and {1} characters.")]
    [Column(TypeName = "text")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Requester")]
    public int RequesterId { get; set; }

    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Range(PriorityIds.Critical, PriorityIds.Low, ErrorMessage = "Please select a valid priority.")]
    [Display(Name = "Priority")]
    public int PriorityId { get; set; }

    [Range(TicketStatusIds.New, TicketStatusIds.Cancelled, ErrorMessage = "Invalid ticket status.")]
    [Display(Name = "Status")]
    public int StatusId { get; set; } = TicketStatusIds.New;

    [DataType(DataType.DateTime)]
    [Display(Name = "Created")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [DataType(DataType.DateTime)]
    [Display(Name = "Last Updated")]
    public DateTime? UpdatedAt { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "Resolved")]
    public DateTime? ResolvedAt { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "Closed")]
    public DateTime? ClosedAt { get; set; }

    // Soft delete
    [Display(Name = "Deleted")]
    public bool IsDeleted { get; set; }

    [DataType(DataType.DateTime)]
    public DateTime? DeletedAt { get; set; }

    public int? DeletedById { get; set; }

    // Derived display value (not a column): HD-000123
    [NotMapped]
    [Display(Name = "Ticket Number")]
    public string TicketNumber => $"HD-{TicketId:D6}";

    // Relationships
    [ForeignKey(nameof(RequesterId))]
    public ApplicationUser Requester { get; set; } = null!;

    [ForeignKey(nameof(CategoryId))]
    public TicketCategory Category { get; set; } = null!;

    [ForeignKey(nameof(PriorityId))]
    public TicketPriority Priority { get; set; } = null!;

    [ForeignKey(nameof(StatusId))]
    public TicketStatus Status { get; set; } = null!;

    [ForeignKey(nameof(DeletedById))]
    public ApplicationUser? DeletedBy { get; set; }

    public ICollection<TicketAssignment> Assignments { get; set; } = new List<TicketAssignment>();
    public ICollection<TicketUpdate> Updates { get; set; } = new List<TicketUpdate>();
    public TicketFeedback? Feedback { get; set; }
}