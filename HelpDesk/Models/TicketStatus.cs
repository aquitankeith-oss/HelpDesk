using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Models;

[Table("TicketStatuses")]
[Index(nameof(Name), IsUnique = true, Name = "UQ_TicketStatuses_Name")]
public class TicketStatus
{
    [Key]
    public int StatusId { get; set; }

    [Required(ErrorMessage = "Status name is required.")]
    [StringLength(30, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Display(Name = "Status")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Display Order")]
    public byte SortOrder { get; set; }

    /// <summary>True for Closed and Cancelled (no further work).</summary>
    [Display(Name = "Final Status")]
    public bool IsFinal { get; set; }

    // Relationships
    public ICollection<SupportTicket> Tickets { get; set; } = new List<SupportTicket>();
}