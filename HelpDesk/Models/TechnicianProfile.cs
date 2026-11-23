using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HelpDesk.Models;

[Table("TechnicianProfiles")]
public class TechnicianProfile
{
    // Primary key AND foreign key: one-to-one with ApplicationUser
    [Key, ForeignKey(nameof(User))]
    public int UserId { get; set; }

    public ApplicationUser User { get; set; } = null!;

    [StringLength(100, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Display(Name = "Specialization")]
    public string? Specialization { get; set; }

    [Display(Name = "Accepting Tickets")]
    public bool IsAvailable { get; set; } = true;

    [DataType(DataType.DateTime)]
    [Display(Name = "Created")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Relationships
    public ICollection<TicketAssignment> Assignments { get; set; } = new List<TicketAssignment>();
}