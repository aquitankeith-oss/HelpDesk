using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Models;

[Table("TicketAssignments")]
[Index(nameof(ActiveTicketId), IsUnique = true, Name = "UQ_TicketAssignments_OneActive")]
[Index(nameof(TicketId), nameof(AssignedAt), Name = "IX_Assignments_Ticket")]
[Index(nameof(TechnicianId), nameof(UnassignedAt), Name = "IX_Assignments_Technician")]
public class TicketAssignment
{
    [Key]
    public int AssignmentId { get; set; }

    public int TicketId { get; set; }

    [Display(Name = "Technician")]
    public int TechnicianId { get; set; }

    [Display(Name = "Assigned By")]
    public int AssignedById { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "Assigned")]
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Null while this assignment is the active one.</summary>
    [DataType(DataType.DateTime)]
    [Display(Name = "Unassigned")]
    public DateTime? UnassignedAt { get; set; }

    [StringLength(255, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Display(Name = "Note")]
    public string? Note { get; set; }

    /// <summary>
    /// Computed by the database: equals TicketId while the assignment is active, otherwise NULL.
    /// A unique index on it guarantees at most one active assignment per ticket. Never set in code.
    /// </summary>
    [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
    public int? ActiveTicketId { get; private set; }

    // Relationships
    [ForeignKey(nameof(TicketId))]
    public SupportTicket Ticket { get; set; } = null!;

    [ForeignKey(nameof(TechnicianId))]
    public TechnicianProfile Technician { get; set; } = null!;

    [ForeignKey(nameof(AssignedById))]
    public ApplicationUser AssignedBy { get; set; } = null!;
}