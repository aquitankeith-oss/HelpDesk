using System.ComponentModel.DataAnnotations;
using HelpDesk.Services;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HelpDesk.ViewModels;

/// <summary>Search, filters, and page number. Bound from the query string.</summary>
/// 

public enum TicketSortOrder
{
    Newest = 0,
    Oldest = 1,
    Updated = 2,
    Priority = 3,
    Status = 4,
    Title = 5
}
public class TicketListFilter
{
    public const int PageSize = 10;

    [StringLength(100, ErrorMessage = "Search text cannot exceed {1} characters.")]
    public string? Search { get; set; }

    [Range(1, int.MaxValue)]
    public int? StatusId { get; set; }
    [Range(1, int.MaxValue)]
    public int? CategoryId { get; set; }
    [Range(1, int.MaxValue)]
    public int? PriorityId { get; set; }

    public TicketSortOrder Sort { get; set; } = TicketSortOrder.Newest;

    [Range(1, 100000, ErrorMessage = "Invalid page number.")]
    public int Page { get; set; } = 1;
}

public class TicketListItemViewModel
{
    public int TicketId { get; set; }
    public string TicketNumber => $"HD-{TicketId:D6}";
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string PriorityName { get; set; } = string.Empty;
    public byte PriorityLevel { get; set; }
    public int StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;

    public string? TechnicianName { get; set; }
    public DateTime CreatedAt { get; set; }

    public int ResolutionTargetHours { get; set; }

    // The due date is calculated, never stored, so a priority change cannot leave it stale.
    public DateTime DueAt => CreatedAt.AddHours(ResolutionTargetHours);
    public bool IsOverdue => TicketRules.IsOpenForWork(StatusId) && DateTime.UtcNow > DueAt;
}

public class TicketListViewModel
{
    public TicketListFilter Filter { get; set; } = new();
    public IReadOnlyList<TicketListItemViewModel> Tickets { get; set; } = Array.Empty<TicketListItemViewModel>();
    public int TotalCount { get; set; }

    public int TotalPages =>
        Math.Max(1, (int)Math.Ceiling(TotalCount / (double)TicketListFilter.PageSize));

    public IEnumerable<SelectListItem> Statuses { get; set; } = new List<SelectListItem>();
    public IEnumerable<SelectListItem> Categories { get; set; } = new List<SelectListItem>();
    public IEnumerable<SelectListItem> Priorities { get; set; } = new List<SelectListItem>();

    public bool HasActiveFilter =>
        !string.IsNullOrWhiteSpace(Filter.Search) ||
        Filter.StatusId.HasValue || Filter.CategoryId.HasValue || Filter.PriorityId.HasValue;
}