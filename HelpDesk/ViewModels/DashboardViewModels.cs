namespace HelpDesk.ViewModels;

/// <summary>Reusable summary tile (also used by the staff dashboards later).</summary>
public class StatCardViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int Value { get; set; }

    /// <summary>A Bootstrap color name: primary, info, success, secondary, warning, danger.</summary>
    public string Style { get; set; } = "primary";

    public string? Hint { get; set; }
    public string? Url { get; set; }

    /// <summary>Text of the link shown when Url is set.</summary>
    public string LinkText { get; set; } = "View tickets";

    /// <summary>Optional Bootstrap Icons name (without the "bi-" prefix), used by the technician dashboard.</summary>
    public string? Icon { get; set; }
}

public class DashboardTicketViewModel
{
    public int TicketId { get; set; }
    public string TicketNumber => $"HD-{TicketId:D6}";
    public string Title { get; set; } = string.Empty;
    public int StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public string? TechnicianName { get; set; }
    public DateTime LastActivityAt { get; set; }
}

public class EmployeeDashboardViewModel
{
    public string FullName { get; set; } = string.Empty;

    public int TotalCount { get; set; }
    public int OpenCount { get; set; }          // New: waiting to be picked up
    public int InProgressCount { get; set; }    // In Progress plus Waiting for User
    public int WaitingForUserCount { get; set; }
    public int ResolvedCount { get; set; }      // Resolved: waiting for the employee to confirm
    public int ClosedOrCancelledCount { get; set; }

    public IReadOnlyList<DashboardTicketViewModel> NeedsAttention { get; set; } = Array.Empty<DashboardTicketViewModel>();
    public IReadOnlyList<DashboardTicketViewModel> RecentTickets { get; set; } = Array.Empty<DashboardTicketViewModel>();
}