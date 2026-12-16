using System.ComponentModel.DataAnnotations;
using HelpDesk.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HelpDesk.ViewModels;

public static class AdminRoleOptions
{
    public static readonly IReadOnlyList<string> All = new[]
    {
        RoleNames.Employee,
        RoleNames.Technician,
        RoleNames.Administrator
    };
}

// ---------- Users ----------

public class UserListFilter
{
    public const int PageSize = 10;

    [StringLength(100, ErrorMessage = "Search text cannot exceed {1} characters.")]
    public string? Search { get; set; }

    public string? Role { get; set; }

    /// <summary>"active" or "inactive"; empty means both.</summary>
    public string? Status { get; set; }

    public string SortBy { get; set; } = "name";

    public string SortDirection { get; set; } = "asc";

    [Range(1, 100000, ErrorMessage = "Invalid page number.")]
    public int Page { get; set; } = 1;
}

public class UserListItemViewModel
{
    public int Id { get; set; }
    public bool IsCurrentUser { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}

public class UserListViewModel
{
    public UserListFilter Filter { get; set; } = new();
    public IReadOnlyList<UserListItemViewModel> Users { get; set; } = Array.Empty<UserListItemViewModel>();
    public int TotalCount { get; set; }

    public int TotalPages =>
        Math.Max(1, (int)Math.Ceiling(TotalCount / (double)UserListFilter.PageSize));
}

public class CreateUserViewModel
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

    [Required(ErrorMessage = "Please select a role.")]
    [Display(Name = "Role")]
    public string SelectedRole { get; set; } = RoleNames.Employee;

    [StringLength(100, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Display(Name = "Specialization (technicians only)")]
    public string? Specialization { get; set; }

    [BindNever, ValidateNever]
    public IEnumerable<SelectListItem> Departments { get; set; } = new List<SelectListItem>();
}

public class EditUserViewModel
{
    public int Id { get; set; }

    // Shown, not editable: the email is the login name. Carried in a hidden field only so the page can redisplay it.
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "{0} must be between {2} and {1} characters.")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Please select a department.")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [Display(Name = "Account is active")]
    public bool IsActive { get; set; } = true;

    [Required(ErrorMessage = "Please select a role.")]
    [Display(Name = "Role")]
    public string SelectedRole { get; set; } = RoleNames.Employee;

    [StringLength(100, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Display(Name = "Specialization (technicians only)")]
    public string? Specialization { get; set; }

    [Display(Name = "Accepting tickets (technicians only)")]
    public bool IsAvailable { get; set; } = true;

    public bool IsSelf { get; set; }

    [BindNever, ValidateNever]
    public IEnumerable<SelectListItem> Departments { get; set; } = new List<SelectListItem>();
}

public class ResetPasswordViewModel
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "A new password is required.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "{0} must be at least {2} characters long.")]
    [DataType(DataType.Password)]
    [Display(Name = "New Password")]
    public string NewPassword { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Confirm Password")]
    [Compare(nameof(NewPassword), ErrorMessage = "The passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class UserTicketViewModel
{
    public int TicketId { get; set; }
    public string TicketNumber => $"HD-{TicketId:D6}";
    public string Title { get; set; } = string.Empty;
    public int StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class UserDetailsViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public bool IsLockedOut => LockoutEnd.HasValue && LockoutEnd.Value > DateTimeOffset.UtcNow;
    public bool IsSelf { get; set; }

    // Technician section (only filled for technicians)
    public bool IsTechnician { get; set; }
    public string? Specialization { get; set; }
    public bool IsAvailable { get; set; }
    public int OpenAssignedTickets { get; set; }
    public int OverdueAssignedTickets { get; set; }
    public int TotalAssignedTickets { get; set; }
    public int ResolutionsRecorded { get; set; }
    public DateTime? TechnicianMemberSince { get; set; }
    public IReadOnlyList<TechnicianTicketViewModel> RecentAssignedTickets { get; set; } = Array.Empty<TechnicianTicketViewModel>();

    // Tickets this user submitted
    public int TicketsRequested { get; set; }
    public int OpenTicketsRequested { get; set; }
    public IReadOnlyList<UserTicketViewModel> RecentTickets { get; set; } = Array.Empty<UserTicketViewModel>();

    // Pagination of the submitted tickets list
    public const int TicketPageSize = 5;
    public int TicketPage { get; set; } = 1;
    public int TicketTotalPages => Math.Max(1, (int)Math.Ceiling(TicketsRequested / (double)TicketPageSize));
    public int TicketFirstShown => TicketsRequested == 0 ? 0 : (TicketPage - 1) * TicketPageSize + 1;
    public int TicketLastShown => TicketsRequested == 0 ? 0 : TicketFirstShown + RecentTickets.Count - 1;

    // Pagination of the technician's assigned workload table
    public const int WorkloadPageSize = 5;
    public int WorkloadPage { get; set; } = 1;
    public int WorkloadTotalPages => Math.Max(1, (int)Math.Ceiling(OpenAssignedTickets / (double)WorkloadPageSize));
    public int WorkloadFirstShown => OpenAssignedTickets == 0 ? 0 : (WorkloadPage - 1) * WorkloadPageSize + 1;
    public int WorkloadLastShown => OpenAssignedTickets == 0 ? 0 : WorkloadFirstShown + RecentAssignedTickets.Count - 1;

    /// <summary>Tab to show on load: "submitted" (default) or "workload" (technicians only).</summary>
    public string ActiveTab { get; set; } = "submitted";
}

// ---------- Categories ----------

public class CategoryListItemViewModel
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int TicketCount { get; set; }
}

public class CategoryFormViewModel
{
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Category name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "{0} must be between {2} and {1} characters.")]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(255, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}

// ---------- Contact messages and deleted tickets ----------

public class MessageListViewModel
{
    public const int PageSize = 10;

    public IReadOnlyList<ContactMessage> Messages { get; set; } = Array.Empty<ContactMessage>();
    public bool UnreadOnly { get; set; }
    public int Page { get; set; } = 1;
    public int TotalCount { get; set; }
    public int UnreadCount { get; set; }
    public int ReadCount { get; set; }
    public int FilteredCount { get; set; }

    public int TotalPages => Math.Max(1, (int)Math.Ceiling(FilteredCount / (double)PageSize));
}

public class DeletedTicketItemViewModel
{
    public int TicketId { get; set; }
    public string TicketNumber => $"HD-{TicketId:D6}";
    public string Title { get; set; } = string.Empty;
    public string RequesterName { get; set; } = string.Empty;
    public string StatusName { get; set; } = string.Empty;
    public DateTime? DeletedAt { get; set; }
    public string? DeletedByName { get; set; }
}

public class DeletedTicketDetailsViewModel : DeletedTicketItemViewModel
{
    public string Description { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string PriorityName { get; set; } = string.Empty;
    public int PriorityLevel { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<DeletedTicketUpdateViewModel> Updates { get; set; } = new();
}

public class DeletedTicketUpdateViewModel
{
    public TicketUpdateType UpdateType { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string? Message { get; set; }
    public DateTime CreatedAt { get; set; }
}