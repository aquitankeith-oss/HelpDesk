using System.ComponentModel.DataAnnotations;
using HelpDesk.Models;
using HelpDesk.Services;

namespace HelpDesk.ViewModels;

public class TimelineItemViewModel
{
    public int UpdateId { get; set; }
    public int? NewStatusId { get; set; }
    public TicketUpdateType UpdateType { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public bool IsFromRequester { get; set; }
    public string? Message { get; set; }
    public string? OldStatus { get; set; }
    public string? NewStatus { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Only filled for Resolution entries. The root cause is shared with the requester.</summary>
    public string? RootCause { get; set; }
}

public class TicketDetailsViewModel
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

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ClosedAt { get; set; }

    public int ResolutionTargetHours { get; set; }
    public DateTime DueAt => CreatedAt.AddHours(ResolutionTargetHours);
    public bool IsOverdue => TicketRules.IsOpenForWork(StatusId) && DateTime.UtcNow > DueAt;

    public string? AssignedTechnicianName { get; set; }

    // What the current user may do, decided by the service
    public bool CanEdit { get; set; }
    public bool CanComment { get; set; }

    public bool CanRespondToResolution { get; set; }

    public IReadOnlyList<TimelineItemViewModel> Timeline { get; set; } = Array.Empty<TimelineItemViewModel>();

    /// <summary>The latest resolution entry, shown in its own panel once the ticket is Resolved or Closed.</summary>
    public TimelineItemViewModel? Resolution { get; set; }
    public TimelineItemViewModel? InformationRequest { get; set; }
    public AddCommentViewModel NewComment { get; set; } = new();
}

public class AddCommentViewModel
{
    [Required(ErrorMessage = "Please enter a comment.")]
    [StringLength(2000, MinimumLength = 2, ErrorMessage = "{0} must be between {2} and {1} characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Add a comment")]
    public string Message { get; set; } = string.Empty;
}