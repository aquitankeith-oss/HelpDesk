using System.Globalization;
using HelpDesk.Data;
using HelpDesk.Models;
using HelpDesk.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Services;

public class AdminReportService : IAdminReportService
{
    private sealed record ResolvedRow(DateTime ResolvedAt, int PriorityId, double Hours);

    private readonly ApplicationDbContext _db;
    private readonly ITechnicianAdminService _technicians;

    public AdminReportService(ApplicationDbContext db, ITechnicianAdminService technicians)
    {
        _db = db;
        _technicians = technicians;
    }

    private static string Bar(string badgeClass) => badgeClass.Replace("text-bg-", "bg-");

    public async Task<AdminReportViewModel> GetReportAsync(DateOnly from, DateOnly to)
    {
        // [start, end) in UTC. The end is the start of the day after the last day.
        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var model = new AdminReportViewModel { From = from, To = to };

        // ---------- Tickets created in the range ----------

        model.TicketsCreated = await _db.SupportTickets.CountAsync(t =>
            !t.IsDeleted && t.CreatedAt >= start && t.CreatedAt < end);

        var categories = await _db.TicketCategories.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new
            {
                c.Name,
                c.IsActive,
                Count = c.Tickets.Count(t => !t.IsDeleted && t.CreatedAt >= start && t.CreatedAt < end)
            })
            .ToListAsync();
        model.ByCategory = categories
            .Select(c => new BarRowViewModel
            {
                Label = c.IsActive ? c.Name : c.Name + " (inactive)",
                Value = c.Count,
                CssClass = "bg-primary"
            })
            .ToList();

        var priorities = await _db.TicketPriorities.AsNoTracking()
            .OrderBy(p => p.Level)
            .Select(p => new
            {
                p.PriorityId,
                p.Name,
                p.Level,
                p.ResolutionTargetHours,
                Count = p.Tickets.Count(t => !t.IsDeleted && t.CreatedAt >= start && t.CreatedAt < end)
            })
            .ToListAsync();
        model.ByPriority = priorities
            .Select(p => new BarRowViewModel
            {
                Label = p.Name,
                Value = p.Count,
                CssClass = Bar(BadgeStyles.Priority(p.Level))
            })
            .ToList();

        var statuses = await _db.TicketStatuses.AsNoTracking()
            .OrderBy(s => s.SortOrder)
            .Select(s => new
            {
                s.StatusId,
                s.Name,
                Count = s.Tickets.Count(t => !t.IsDeleted && t.CreatedAt >= start && t.CreatedAt < end)
            })
            .ToListAsync();
        model.ByStatus = statuses
            .Select(s => new BarRowViewModel
            {
                Label = s.StatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : s.Name,
                Value = s.Count,
                CssClass = Bar(BadgeStyles.Status(s.StatusId))
            })
            .ToList();

        // ---------- Tickets resolved in the range ----------

        var resolvedData = await _db.SupportTickets.AsNoTracking()
            .Where(t => !t.IsDeleted && t.ResolvedAt != null && t.ResolvedAt >= start && t.ResolvedAt < end)
            .Select(t => new { ResolvedAt = t.ResolvedAt!.Value, t.CreatedAt, t.PriorityId })
            .ToListAsync();

        var resolved = resolvedData
            .Select(r => new ResolvedRow(r.ResolvedAt, r.PriorityId, (r.ResolvedAt - r.CreatedAt).TotalHours))
            .ToList();

        model.TicketsResolved = resolved.Count;
        model.AverageResolutionHours = resolved.Count >= AdminReportViewModel.MinSampleForAverage
            ? resolved.Average(r => r.Hours)
            : null;

        model.ResolutionByPriority = priorities
            .Select(p =>
            {
                var hours = resolved.Where(r => r.PriorityId == p.PriorityId).Select(r => r.Hours).ToList();
                return new ResolutionByPriorityViewModel
                {
                    PriorityName = p.Name,
                    Level = p.Level,
                    TargetHours = p.ResolutionTargetHours,
                    ResolvedCount = hours.Count,
                    AverageHours = hours.Count >= AdminReportViewModel.MinSampleForAverage
                        ? hours.Average()
                        : null
                };
            })
            .ToList();

        // Resolved over time: one bar per day for ranges up to 31 days, otherwise one bar per month.
        // Empty days and months are included so gaps are visible.
        var buckets = new List<BarRowViewModel>();
        if (to.DayNumber - from.DayNumber + 1 <= 31)
        {
            model.ResolvedBucketLabel = "per day";
            for (var day = from; day <= to; day = day.AddDays(1))
            {
                var current = day;
                buckets.Add(new BarRowViewModel
                {
                    Label = day.ToString("ddd d MMM", CultureInfo.InvariantCulture),
                    Value = resolved.Count(r => DateOnly.FromDateTime(r.ResolvedAt) == current),
                    CssClass = "bg-success"
                });
            }
        }
        else
        {
            model.ResolvedBucketLabel = "per month";
            var last = new DateOnly(to.Year, to.Month, 1);
            for (var month = new DateOnly(from.Year, from.Month, 1); month <= last; month = month.AddMonths(1))
            {
                var current = month;
                buckets.Add(new BarRowViewModel
                {
                    Label = month.ToString("MMM yyyy", CultureInfo.InvariantCulture),
                    Value = resolved.Count(r => r.ResolvedAt.Year == current.Year && r.ResolvedAt.Month == current.Month),
                    CssClass = "bg-success"
                });
            }
        }

        model.ResolvedOverTime = buckets;

        // ---------- Technician workload ----------

        model.Technicians = await _technicians.GetWorkloadAsync(start, end);

        return model;
    }
}