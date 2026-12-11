using HelpDesk.Models;

namespace HelpDesk.ViewModels;

/// <summary>One bar in a bar chart.</summary>
public class BarRowViewModel
{
    public string Label { get; set; } = string.Empty;
    public int Value { get; set; }

    /// <summary>A Bootstrap background class, for example bg-primary.</summary>
    public string CssClass { get; set; } = "bg-primary";
}

public class BarChartViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string EmptyText { get; set; } = "No data yet.";
    public IReadOnlyList<BarRowViewModel> Rows { get; set; } = Array.Empty<BarRowViewModel>();
}

public class RecentActivityViewModel
{
    public int TicketId { get; set; }
    public string TicketNumber => $"HD-{TicketId:D6}";
    public string TicketTitle { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public TicketUpdateType UpdateType { get; set; }
    public string? Message { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminDashboardViewModel
{
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int TotalTechnicians { get; set; }
    public int ActiveTechnicians { get; set; }

    public int TotalTickets { get; set; }
    public int OpenTickets { get; set; }          // status New
    public int InProgressTickets { get; set; }    // In Progress + Waiting for User
    public int ResolvedTickets { get; set; }
    public int CriticalTickets { get; set; }      // unresolved only
    public int HighTickets { get; set; }          // unresolved only
    public int UnassignedTickets { get; set; }    // New and nobody assigned
    public int OverdueTickets { get; set; }       // open and past the resolution target

    public IReadOnlyList<BarRowViewModel> ByStatus { get; set; } = Array.Empty<BarRowViewModel>();
    public IReadOnlyList<BarRowViewModel> ByPriority { get; set; } = Array.Empty<BarRowViewModel>();
    public IReadOnlyList<BarRowViewModel> ByCategory { get; set; } = Array.Empty<BarRowViewModel>();
    public IReadOnlyList<RecentActivityViewModel> RecentActivity { get; set; } = Array.Empty<RecentActivityViewModel>();
}