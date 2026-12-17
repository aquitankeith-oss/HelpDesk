using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace HelpDesk.Models;

[Table("Users")]
public class ApplicationUser : IdentityUser<int>
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "{0} must be between {2} and {1} characters.")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [ForeignKey(nameof(DepartmentId))]
    public Department Department { get; set; } = null!;

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    [DataType(DataType.DateTime)]
    [Display(Name = "Created")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [DataType(DataType.DateTime)]
    [Display(Name = "Last Login")]
    public DateTime? LastLoginAt { get; set; }

    // Per-admin Google account used only for sending visitor replies.
    [StringLength(320)]
    public string? GoogleEmail { get; set; }

    [StringLength(4000)]
    public string? GoogleRefreshTokenProtected { get; set; }

    public DateTime? GoogleConnectedAt { get; set; }

    // Identity properties re-declared only to add validation and display names
    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(150, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Display(Name = "Email Address")]
    public override string? Email { get; set; }

    [Phone(ErrorMessage = "Please enter a valid phone number.")]
    [StringLength(30, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Display(Name = "Phone Number")]
    public override string? PhoneNumber { get; set; }

    // Relationships
    public TechnicianProfile? TechnicianProfile { get; set; }

    [InverseProperty(nameof(SupportTicket.Requester))]
    public ICollection<SupportTicket> RequestedTickets { get; set; } = new List<SupportTicket>();

    [InverseProperty(nameof(TicketUpdate.Author))]
    public ICollection<TicketUpdate> TicketUpdates { get; set; } = new List<TicketUpdate>();

    [InverseProperty(nameof(TicketAssignment.AssignedBy))]
    public ICollection<TicketAssignment> AssignmentsMade { get; set; } = new List<TicketAssignment>();
}