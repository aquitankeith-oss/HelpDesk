using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HelpDesk.Models;

/// <summary>
/// Structured detail for a Resolution timeline entry. One-to-one with TicketUpdate.
/// The description, date, and technician are NOT repeated here: they come from the update row.
/// </summary>
[Table("TicketResolutions")]
public class TicketResolution
{
    // Primary key AND foreign key
    [Key, ForeignKey(nameof(Update))]
    public int UpdateId { get; set; }

    [Required(ErrorMessage = "Please record the troubleshooting steps you took.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "{0} must be between {2} and {1} characters.")]
    [Column(TypeName = "text")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Troubleshooting steps")]
    public string TroubleshootingSteps { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Display(Name = "Root cause")]
    public string? RootCause { get; set; }

    public TicketUpdate Update { get; set; } = null!;
}