using System.ComponentModel.DataAnnotations;
using HelpDesk.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HelpDesk.ViewModels;

public class CreateTicketViewModel
{
    [Required(ErrorMessage = "Please enter a title.")]
    [StringLength(150, MinimumLength = 5, ErrorMessage = "{0} must be between {2} and {1} characters.")]
    [Display(Name = "Title")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please describe the problem.")]
    [StringLength(4000, MinimumLength = 10, ErrorMessage = "{0} must be between {2} and {1} characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Describe the problem")]
    public string Description { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Please select a category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Range(PriorityIds.Critical, PriorityIds.Low, ErrorMessage = "Please select a valid priority.")]
    [Display(Name = "Priority")]
    public int PriorityId { get; set; }

    // Dropdown data, filled by the controller; never bound from the form
    [BindNever, ValidateNever]
    public IEnumerable<SelectListItem> Categories { get; set; } = new List<SelectListItem>();

    [BindNever, ValidateNever]
    public IEnumerable<SelectListItem> Priorities { get; set; } = new List<SelectListItem>();
}