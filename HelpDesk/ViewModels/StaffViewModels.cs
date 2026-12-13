using System.ComponentModel.DataAnnotations;
using HelpDesk.Models;
using HelpDesk.Services;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HelpDesk.ViewModels;

public enum StaffListView
{
    Queue = 0,  // new tickets nobody has taken yet
    Mine = 1,   // tickets currently assigned to me
    All = 2     // every ticket (administrators only)
}

public enum StaffSortOrder
{
    Default = 0,   // work lists: most urgent first. All tickets: newest first.
    Newest = 1,
    Oldest = 2,
    Updated = 3,
    Priority = 4
}

/// <summary>Search, filters, tab, sort, and page. Bound from the query string.</summary>
public class StaffTicketFilter
{
    public const int PageSize = 10;

    [StringLength(100, ErrorMessage = "Search text cannot exceed {1} characters.")]
    public string? Search { get; set; }

    [Range(1, int.MaxValue)]
    public int? StatusId { get; set; }
    public bool OverdueOnly { get; set; }
    [Range(1, int.MaxValue)]
    public int? CategoryId { get; set; }
    [Range(1, int.MaxValue)]
    public int? PriorityId { get; set; }

    public StaffListView View { get; set; } = StaffListView.Queue;
    public StaffSortOrder Sort { get; set; } = StaffSortOrder.Default;

    [Range(1, 100000, ErrorMessage = "Invalid page number.")]
    public int Page { get; set; } = 1;
}

public class StaffTicketListItemViewModel
{
    public int TicketId { get; set; }
    public string TicketNumber => $"HD-{TicketId:D6}";
    public string Title { get; set; } = string.Empty;
    public string RequesterName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string PriorityName { get; set; } = string.Empty;
    public byte PriorityLevel { get; set; }
    public int StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public string? TechnicianName { get; set; }
    public DateTime CreatedAt { get; set; }
    public int ResolutionTargetHours { get; set; }

    public DateTime DueAt => CreatedAt.AddHours(ResolutionTargetHours);
    public bool IsOverdue => TicketRules.IsOpenForWork(StatusId) && DateTime.UtcNow > DueAt;
}

public class StaffTicketListViewModel
{
    public StaffTicketFilter Filter { get; set; } = new();
    public IReadOnlyList<StaffTicketListItemViewModel> Tickets { get; set; } = Array.Empty<StaffTicketListItemViewModel>();
    public int TotalCount { get; set; }

    public int TotalPages =>
        Math.Max(1, (int)Math.Ceiling(TotalCount / (double)StaffTicketFilter.PageSize));

    public int QueueCount { get; set; }
    public int MineCount { get; set; }
    public bool IsAdmin { get; set; }

    public IEnumerable<SelectListItem> Statuses { get; set; } = new List<SelectListItem>();
    public IEnumerable<SelectListItem> Categories { get; set; } = new List<SelectListItem>();
    public IEnumerable<SelectListItem> Priorities { get; set; } = new List<SelectListItem>();

    public bool HasActiveFilter =>
        !string.IsNullOrWhiteSpace(Filter.Search) ||
        Filter.StatusId.HasValue || Filter.OverdueOnly || Filter.CategoryId.HasValue || Filter.PriorityId.HasValue;
}

// ---------- Ticket details for staff ----------

public class StaffTimelineItemViewModel
{
    public TicketUpdateType UpdateType { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string? OldStatus { get; set; }
    public string? NewStatus { get; set; }
    public DateTime CreatedAt { get; set; }

    // Only filled for Resolution entries
    public string? TroubleshootingSteps { get; set; }
    public string? RootCause { get; set; }

    public bool IsInternal => UpdateType == TicketUpdateType.InternalNote;
}

public class AssignmentHistoryItemViewModel
{
    public int TechnicianId { get; set; }
    public string TechnicianName { get; set; } = string.Empty;
    public string AssignedByName { get; set; } = string.Empty;
    public DateTime AssignedAt { get; set; }
    public DateTime? UnassignedAt { get; set; }
    public string? Note { get; set; }
}

public class StaffTicketDetailsViewModel
{
    public int TicketId { get; set; }
    public string TicketNumber => $"HD-{TicketId:D6}";
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int PriorityId { get; set; }
    public string PriorityName { get; set; } = string.Empty;
    public byte PriorityLevel { get; set; }
    public int StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;

    public string RequesterName { get; set; } = string.Empty;
    public string? RequesterEmail { get; set; }
    public string? RequesterPhone { get; set; }
    public string DepartmentName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public int ResolutionTargetHours { get; set; }
    public DateTime DueAt => CreatedAt.AddHours(ResolutionTargetHours);
    public bool IsOverdue => TicketRules.IsOpenForWork(StatusId) && DateTime.UtcNow > DueAt;

    public string? ActiveTechnicianName { get; set; }
    public bool IsAssignedToMe { get; set; }

    // What the current user may do, decided by the service (the view only displays it)
    public bool CanClaim { get; set; }
    public bool CanAssign { get; set; }
    public bool CanWork { get; set; }
    public bool CanResolve { get; set; }
    public bool CanSetWaiting { get; set; }
    public bool CanResume { get; set; }
    public bool CanClose { get; set; }
    public bool CanDelete { get; set; }
    public bool HasAnyAction => CanClaim || CanAssign || CanWork || CanClose || CanDelete;

    public IReadOnlyList<StaffTimelineItemViewModel> Timeline { get; set; } = Array.Empty<StaffTimelineItemViewModel>();
    public IReadOnlyList<AssignmentHistoryItemViewModel> Assignments { get; set; } = Array.Empty<AssignmentHistoryItemViewModel>();

    /// <summary>The most recent resolution entry, shown as the resolution record once Resolved or Closed.</summary>
    public StaffTimelineItemViewModel? LatestResolution { get; set; }

    // Forms
    public StaffMessageViewModel NewMessage { get; set; } = new();
    public ResolveViewModel Resolve { get; set; } = new();
    public AssignViewModel Assign { get; set; } = new();
    public ClassifyViewModel Classify { get; set; } = new();

    // Dropdown data, filled by the controller
    public IEnumerable<SelectListItem> Categories { get; set; } = new List<SelectListItem>();
    public IEnumerable<SelectListItem> Priorities { get; set; } = new List<SelectListItem>();
    public IEnumerable<SelectListItem> Technicians { get; set; } = new List<SelectListItem>();
}

public enum StaffMessageKind
{
    Comment = 0,          // visible to the requester
    Troubleshooting = 1,  // internal
    Diagnostic = 2        // internal
}

public class StaffMessageViewModel
{
    [Required(ErrorMessage = "Please enter a message.")]
    [StringLength(2000, MinimumLength = 2, ErrorMessage = "{0} must be between {2} and {1} characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Message to add")]
    public string Message { get; set; } = string.Empty;

    [EnumDataType(typeof(StaffMessageKind), ErrorMessage = "Invalid entry type.")]
    [Display(Name = "Entry type")]
    public StaffMessageKind Kind { get; set; } = StaffMessageKind.Comment;
}

public class ResolveViewModel
{
    [Required(ErrorMessage = "Please record the troubleshooting steps you took.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "{0} must be between {2} and {1} characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Troubleshooting steps taken")]
    public string TroubleshootingSteps { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Root cause (if known)")]
    public string? RootCause { get; set; }

    [Required(ErrorMessage = "Please describe how the problem was resolved.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "{0} must be between {2} and {1} characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Resolution description")]
    public string Message { get; set; } = string.Empty;
}

public class AssignViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Please select a technician.")]
    [Display(Name = "Technician")]
    public int TechnicianId { get; set; }

    [StringLength(255, ErrorMessage = "{0} cannot exceed {1} characters.")]
    [Display(Name = "Note (optional)")]
    public string? Note { get; set; }
}

public class ClassifyViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Please select a category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Range(PriorityIds.Critical, PriorityIds.Low, ErrorMessage = "Please select a valid priority.")]
    [Display(Name = "Priority")]
    public int PriorityId { get; set; }
}