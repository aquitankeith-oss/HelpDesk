using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace HelpDesk.Models;

[Table("Roles")]
public class ApplicationRole : IdentityRole<int>
{
    [StringLength(255, ErrorMessage = "{0} cannot exceed {1} characters.")]
    public string? Description { get; set; }
}