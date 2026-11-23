using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Models;

[Table("Departments")]
[Index(nameof(Name), IsUnique = true, Name = "UQ_Departments_Name")]
public class Department
{
    [Key]
    public int DepartmentId { get; set; }

    [Required(ErrorMessage = "Department name is required.")]
    [StringLength(100, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Display(Name = "Department")]
    public string Name { get; set; } = string.Empty;

    [StringLength(255, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [DataType(DataType.MultilineText)]
    public string? Description { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    // Relationships
    public ICollection<ApplicationUser> Users { get; set; } = new List<ApplicationUser>();
}