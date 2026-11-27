using System.ComponentModel.DataAnnotations;

namespace HelpDesk.ViewModels;

public class PriorityListItemViewModel
{
    public int PriorityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public byte Level { get; set; }
    public int ResolutionTargetHours { get; set; }
    public int TicketCount { get; set; }
    public int OpenCount { get; set; }
}

public class PriorityFormViewModel
{
    public int PriorityId { get; set; }

    /// <summary>Shown but never editable. The urgency order is fixed.</summary>
    public byte Level { get; set; }

    [Required(ErrorMessage = "Priority name is required.")]
    [StringLength(30, MinimumLength = 2, ErrorMessage = "{0} must be between {2} and {1} characters.")]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Range(1, 720, ErrorMessage = "{0} must be between {1} and {2} hours.")]
    [Display(Name = "Resolution target (hours)")]
    public int ResolutionTargetHours { get; set; }
}