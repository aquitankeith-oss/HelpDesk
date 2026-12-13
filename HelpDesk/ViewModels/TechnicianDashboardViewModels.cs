using HelpDesk.Services;

namespace HelpDesk.ViewModels;

public class StaffDashboardTicketViewModel
{
    public int TicketId { get; set; }
    public string TicketNumber => $"HD-{TicketId:D6}";
    public string Title { get; set; } = string.Empty;
    public string RequesterName { get; set; } = string.Empty;
    public string PriorityName { get; set; } = string.Empty;
    public byte PriorityLevel { get; set; }
    public int StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime LastActivityAt { get; set; }
    public int ResolutionTargetHours { get; set; }

    public DateTime? InformationResponseAt { get; set; }

    public DateTime DueAt => CreatedAt.AddHours(ResolutionTargetHours);
    public bool IsOverdue => TicketRules.IsOpenForWork(StatusId) && DateTime.UtcNow > DueAt;
}

public class TechnicianDashboardViewModel
{
    public string FullName { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }

    public int QueueCount { get; set; }              // "Open": new tickets nobody has taken
    public int AssignedCount { get; set; }           // everything currently assigned to me
    public int InProgressCount { get; set; }
    public int WaitingCount { get; set; }
    public int ResolvedAwaitingCount { get; set; }   // resolved, waiting for the requester to confirm
    public int HighPriorityCount { get; set; }       // my open tickets that are Critical or High
    public int OverdueCount { get; set; }
    public int ResolvedByMeLast30Days { get; set; }

    public IReadOnlyList<StaffDashboardTicketViewModel> InformationResponses { get; set; } = Array.Empty<StaffDashboardTicketViewModel>();
    public IReadOnlyList<StaffDashboardTicketViewModel> PriorityTickets { get; set; } = Array.Empty<StaffDashboardTicketViewModel>();
    public IReadOnlyList<StaffDashboardTicketViewModel> RecentAssignments { get; set; } = Array.Empty<StaffDashboardTicketViewModel>();
    public IReadOnlyList<StaffDashboardTicketViewModel> QueuePreview { get; set; } = Array.Empty<StaffDashboardTicketViewModel>();
}