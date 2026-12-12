using HelpDesk.Data;
using HelpDesk.Models;
using HelpDesk.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Services;

public class AdminDashboardService : IAdminDashboardService
{
    private static readonly int[] OpenStatusIds =
    {
        TicketStatusIds.New, TicketStatusIds.InProgress, TicketStatusIds.WaitingForUser
    };

    private readonly ApplicationDbContext _db;

    public AdminDashboardService(ApplicationDbContext db)
    {
        _db = db;
    }

    private IQueryable<SupportTicket> LiveTickets => _db.SupportTickets.AsNoTracking().Where(t => !t.IsDeleted);

    // Bootstrap bars use bg-* while badges use text-bg-*.
    private static string Bar(string badgeClass) => badgeClass.Replace("text-bg-", "bg-");

    public async Task<AdminDashboardViewModel> GetDashboardAsync()
    {
        var technicianRoleId = await _db.Roles
            .Where(r => r.Name == RoleNames.Technician)
            .Select(r => r.Id)
            .FirstAsync();

        var model = new AdminDashboardViewModel
        {
            TotalUsers = await _db.Users.CountAsync(),
            ActiveUsers = await _db.Users.CountAsync(u => u.IsActive),
            TotalTechnicians = await _db.Users.CountAsync(u =>
                _db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == technicianRoleId)),
            ActiveTechnicians = await _db.Users.CountAsync(u => u.IsActive &&
                _db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == technicianRoleId)),

            TotalTickets = await LiveTickets.CountAsync(),
            OpenTickets = await LiveTickets.CountAsync(t => t.StatusId == TicketStatusIds.New),
            InProgressTickets = await LiveTickets.CountAsync(t =>
                t.StatusId == TicketStatusIds.InProgress || t.StatusId == TicketStatusIds.WaitingForUser),
            ResolvedTickets = await LiveTickets.CountAsync(t => t.StatusId == TicketStatusIds.Resolved),
            CriticalTickets = await LiveTickets.CountAsync(t =>
                t.PriorityId == PriorityIds.Critical && OpenStatusIds.Contains(t.StatusId)),
            HighTickets = await LiveTickets.CountAsync(t =>
                t.PriorityId == PriorityIds.High && OpenStatusIds.Contains(t.StatusId)),
            UnassignedTickets = await LiveTickets.CountAsync(t =>
                t.StatusId == TicketStatusIds.New && !t.Assignments.Any(a => a.UnassignedAt == null))
        };

        // Overdue: still open and past the priority's resolution target.
        var openRows = await LiveTickets
            .Where(t => OpenStatusIds.Contains(t.StatusId))
            .Select(t => new { t.CreatedAt, t.Priority.ResolutionTargetHours })
            .ToListAsync();
        var now = DateTime.UtcNow;
        model.OverdueTickets = openRows.Count(r => now > r.CreatedAt.AddHours(r.ResolutionTargetHours));

        // Charts. Each query starts from the lookup table, so values with zero tickets still appear.
        var statuses = await _db.TicketStatuses.AsNoTracking()
            .OrderBy(s => s.SortOrder)
            .Select(s => new { s.StatusId, s.Name, Count = s.Tickets.Count(t => !t.IsDeleted) })
            .ToListAsync();
        model.ByStatus = statuses
            .Select(s => new BarRowViewModel
            {
                Label = s.StatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : s.Name,
                Value = s.Count,
                CssClass = Bar(BadgeStyles.Status(s.StatusId))
            })
            .ToList();

        var priorities = await _db.TicketPriorities.AsNoTracking()
            .OrderBy(p => p.Level)
            .Select(p => new { p.Name, p.Level, Count = p.Tickets.Count(t => !t.IsDeleted) })
            .ToListAsync();
        model.ByPriority = priorities
            .Select(p => new BarRowViewModel
            {
                Label = p.Name,
                Value = p.Count,
                CssClass = Bar(BadgeStyles.Priority(p.Level))
            })
            .ToList();

        var categories = await _db.TicketCategories.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new { c.Name, c.IsActive, Count = c.Tickets.Count(t => !t.IsDeleted) })
            .ToListAsync();
        model.ByCategory = categories
            .Select(c => new BarRowViewModel
            {
                Label = c.IsActive ? c.Name : c.Name + " (inactive)",
                Value = c.Count,
                CssClass = "bg-primary"
            })
            .ToList();

        model.RecentActivity = await _db.TicketUpdates.AsNoTracking()
            .Where(u => !u.Ticket.IsDeleted)
            .OrderByDescending(u => u.CreatedAt).ThenByDescending(u => u.UpdateId)
            .Take(10)
            .Select(u => new RecentActivityViewModel
            {
                TicketId = u.TicketId,
                TicketTitle = u.Ticket.Title,
                AuthorName = u.Author.FullName,
                UpdateType = u.UpdateType,
                Message = u.Message,
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();

        return model;
    }
}