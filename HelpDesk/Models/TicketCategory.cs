using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Models;

[Table("TicketCategories")]
[Index(nameof(Name), IsUnique = true, Name = "UQ_TicketCategories_Name")]
public class TicketCategory
{
    [Key]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Category name is required.")]
    [StringLength(100, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Display(Name = "Category")]
    public string Name { get; set; } = string.Empty;

    [StringLength(255, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [DataType(DataType.MultilineText)]
    public string? Description { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    // Relationships
    public ICollection<SupportTicket> Tickets { get; set; } = new List<SupportTicket>();
}