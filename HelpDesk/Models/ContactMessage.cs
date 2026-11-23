using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HelpDesk.Models;

[Table("ContactMessages")]
public class ContactMessage
{
    [Key]
    public int ContactMessageId { get; set; }

    [Required(ErrorMessage = "Please enter your name.")]
    [StringLength(100, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Display(Name = "Your Name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(150, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Display(Name = "Email Address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a subject.")]
    [StringLength(150, ErrorMessage = "{0} cannot exceed {1} characters.")]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a message.")]
    [StringLength(4000, MinimumLength = 10, ErrorMessage = "{0} must be between {2} and {1} characters.")]
    [Column(TypeName = "text")]
    [DataType(DataType.MultilineText)]
    public string Message { get; set; } = string.Empty;

    [DataType(DataType.DateTime)]
    [Display(Name = "Submitted")]
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

    [Display(Name = "Read")]
    public bool IsRead { get; set; }
}