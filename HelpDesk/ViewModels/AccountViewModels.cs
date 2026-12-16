using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace HelpDesk.ViewModels;

public class ProfileViewModel
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "{0} must be between {2} and {1} characters.")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Please enter a valid phone number.")]
    [StringLength(30, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }

    // Display only. [BindNever] means they can never be changed by posting extra form fields.
    [BindNever, ValidateNever] public string Email { get; set; } = string.Empty;
    [BindNever, ValidateNever] public string DepartmentName { get; set; } = string.Empty;
    [BindNever, ValidateNever] public List<string> Roles { get; set; } = new();
    [BindNever, ValidateNever] public DateTime CreatedAt { get; set; }
    [BindNever, ValidateNever] public DateTime? LastLoginAt { get; set; }
    [BindNever, ValidateNever] public bool GoogleMailConnected { get; set; }
    [BindNever, ValidateNever] public string? GoogleMailAddress { get; set; }
}

public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Please enter your current password.")]
    [DataType(DataType.Password)]
    [Display(Name = "Current Password")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a new password.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "{0} must be at least {2} characters long.")]
    [DataType(DataType.Password)]
    [Display(Name = "New Password")]
    public string NewPassword { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Confirm New Password")]
    [Compare(nameof(NewPassword), ErrorMessage = "The passwords do not match.")]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}