using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Models;

[Table("TicketPriorities")]
[Index(nameof(Name), IsUnique = true, Name = "UQ_TicketPriorities_Name")]
[Index(nameof(Level), IsUnique = true, Name = "UQ_TicketPriorities_Level")]
public class TicketPriority
{
    [Key]
    public int PriorityId { get; set; }

    [Required(ErrorMessage = "Priority name is required.")]
    [StringLength(30, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Display(Name = "Priority")]
    public string Name { get; set; } = string.Empty;

    /// <summary>1 = most urgent.</summary>
    [Range(1, 4, ErrorMessage = "{0} must be between {1} and {2}.")]
    [Display(Name = "Urgency Level")]
    public byte Level { get; set; }

    [Range(1, 720, ErrorMessage = "{0} must be between {1} and {2} hours.")]
    [Display(Name = "Resolution Target (hours)")]
    public int ResolutionTargetHours { get; set; }

    // Relationships
    public ICollection<SupportTicket> Tickets { get; set; } = new List<SupportTicket>();
}