using System.ComponentModel.DataAnnotations;
using HelpDesk.Services;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HelpDesk.ViewModels;

public class TechnicianListFilter
{
    [StringLength(100, ErrorMessage = "Search text cannot exceed {1} characters.")]
    public string? Search { get; set; }

    /// <summary>"active" or "inactive"; empty means both.</summary>
    public string? Status { get; set; }
}

public class TechnicianWorkloadViewModel
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string? Specialization { get; set; }
    public bool IsActive { get; set; }
    public bool IsAvailable { get; set; }

    public int OpenTickets { get; set; }
    public int OverdueTickets { get; set; }
    public int TotalAssigned { get; set; }
    public int ResolvedInPeriod { get; set; }
}

public class TechnicianListViewModel
{
    public TechnicianListFilter Filter { get; set; } = new();
    public IReadOnlyList<TechnicianWorkloadViewModel> Technicians { get; set; } = Array.Empty<TechnicianWorkloadViewModel>();

    /// <summary>The busiest technician sets the scale of the workload bars.</summary>
    public int MaxOpenTickets => Technicians.Count == 0 ? 0 : Technicians.Max(t => t.OpenTickets);
}

public class TechnicianTicketViewModel
{
    public int TicketId { get; set; }
    public string TicketNumber => $"HD-{TicketId:D6}";
    public string Title { get; set; } = string.Empty;
    public string PriorityName { get; set; } = string.Empty;
    public byte PriorityLevel { get; set; }
    public int StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime AssignedAt { get; set; }
    public int ResolutionTargetHours { get; set; }

    public DateTime DueAt => CreatedAt.AddHours(ResolutionTargetHours);
    public bool IsOverdue => TicketRules.IsOpenForWork(StatusId) && DateTime.UtcNow > DueAt;
}

public class TechnicianDetailsViewModel
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string? Specialization { get; set; }
    public bool IsActive { get; set; }
    public bool IsAvailable { get; set; }
    public DateTime MemberSince { get; set; }
    public DateTime? LastLoginAt { get; set; }

    public int TotalAssigned { get; set; }
    public int ResolutionsRecorded { get; set; }
    public IReadOnlyList<TechnicianTicketViewModel> OpenTickets { get; set; } = Array.Empty<TechnicianTicketViewModel>();

    public int OverdueCount => OpenTickets.Count(t => t.IsOverdue);
}

public class CreateTechnicianViewModel
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "{0} must be between {2} and {1} characters.")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(150, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Display(Name = "Email Address")]
    public string Email { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Please select a department.")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [Required(ErrorMessage = "A temporary password is required.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "{0} must be at least {2} characters long.")]
    [DataType(DataType.Password)]
    [Display(Name = "Temporary Password")]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Confirm Password")]
    [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Display(Name = "Specialization")]
    public string? Specialization { get; set; }

    [BindNever, ValidateNever]
    public IEnumerable<SelectListItem> Departments { get; set; } = new List<SelectListItem>();
}

public class EditTechnicianViewModel
{
    public int Id { get; set; }

    // Shown, not editable: the email is the login name.
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "{0} must be between {2} and {1} characters.")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Please select a department.")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [StringLength(100, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Display(Name = "Specialization")]
    public string? Specialization { get; set; }

    [Display(Name = "Accepting tickets")]
    public bool IsAvailable { get; set; } = true;

    [Display(Name = "Account is active")]
    public bool IsActive { get; set; } = true;

    public bool IsSelf { get; set; }

    [BindNever, ValidateNever]
    public IEnumerable<SelectListItem> Departments { get; set; } = new List<SelectListItem>();
}