using HelpDesk.Data;
using HelpDesk.Models;
using HelpDesk.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Services;

public class TechnicianAdminService : ITechnicianAdminService
{
    private static readonly int[] OpenStatusIds =
    {
        TicketStatusIds.New, TicketStatusIds.InProgress, TicketStatusIds.WaitingForUser
    };

    private readonly ApplicationDbContext _db;

    public TechnicianAdminService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<TechnicianWorkloadViewModel>> GetWorkloadAsync(DateTime periodStartUtc, DateTime periodEndUtc)
    {
        var technicianRoleId = await _db.Roles
            .Where(r => r.Name == RoleNames.Technician)
            .Select(r => r.Id)
            .FirstAsync();

        // A profile row outlives the role, so keep only users who are still technicians.
        var technicians = await _db.TechnicianProfiles.AsNoTracking()
            .Where(p => _db.UserRoles.Any(ur => ur.UserId == p.UserId && ur.RoleId == technicianRoleId))
            .OrderBy(p => p.User.FullName)
            .Select(p => new TechnicianWorkloadViewModel
            {
                UserId = p.UserId,
                FullName = p.User.FullName,
                Email = p.User.Email ?? string.Empty,
                DepartmentName = p.User.Department.Name,
                Specialization = p.Specialization,
                IsActive = p.User.IsActive,
                IsAvailable = p.IsAvailable
            })
            .ToListAsync();

        // Open tickets assigned right now.
        var openRows = await _db.TicketAssignments.AsNoTracking()
            .Where(a => a.UnassignedAt == null && !a.Ticket.IsDeleted &&
                        OpenStatusIds.Contains(a.Ticket.StatusId))
            .Select(a => new { a.TechnicianId, a.Ticket.CreatedAt, a.Ticket.Priority.ResolutionTargetHours })
            .ToListAsync();

        // Distinct tickets ever assigned (a ticket reassigned back to someone counts once).
        var assignedRows = await _db.TicketAssignments.AsNoTracking()
            .Where(a => !a.Ticket.IsDeleted)
            .Select(a => new { a.TechnicianId, a.TicketId })
            .Distinct()
            .ToListAsync();

        // Resolution entries recorded in the period, per author.
        var resolved = await _db.TicketUpdates.AsNoTracking()
            .Where(u => u.UpdateType == TicketUpdateType.Resolution &&
                        u.CreatedAt >= periodStartUtc && u.CreatedAt < periodEndUtc &&
                        !u.Ticket.IsDeleted)
            .GroupBy(u => u.AuthorId)
            .Select(g => new { AuthorId = g.Key, Count = g.Count() })
            .ToListAsync();

        var now = DateTime.UtcNow;
        foreach (var t in technicians)
        {
            var mine = openRows.Where(r => r.TechnicianId == t.UserId).ToList();
            t.OpenTickets = mine.Count;
            t.OverdueTickets = mine.Count(r => now > r.CreatedAt.AddHours(r.ResolutionTargetHours));
            t.TotalAssigned = assignedRows.Count(r => r.TechnicianId == t.UserId);
            t.ResolvedInPeriod = resolved.FirstOrDefault(r => r.AuthorId == t.UserId)?.Count ?? 0;
        }

        return technicians;
    }

    public async Task<TechnicianDetailsViewModel?> GetDetailsAsync(int technicianId)
    {
        var technicianRoleId = await _db.Roles
            .Where(r => r.Name == RoleNames.Technician)
            .Select(r => r.Id)
            .FirstAsync();

        var isTechnician = await _db.UserRoles
            .AnyAsync(ur => ur.UserId == technicianId && ur.RoleId == technicianRoleId);
        if (!isTechnician)
        {
            return null;
        }

        var model = await _db.TechnicianProfiles.AsNoTracking()
            .Where(p => p.UserId == technicianId)
            .Select(p => new TechnicianDetailsViewModel
            {
                UserId = p.UserId,
                FullName = p.User.FullName,
                Email = p.User.Email ?? string.Empty,
                PhoneNumber = p.User.PhoneNumber,
                DepartmentName = p.User.Department.Name,
                Specialization = p.Specialization,
                IsActive = p.User.IsActive,
                IsAvailable = p.IsAvailable,
                MemberSince = p.CreatedAt,
                LastLoginAt = p.User.LastLoginAt
            })
            .FirstOrDefaultAsync();

        if (model is null)
        {
            return null;
        }

        model.OpenTickets = await _db.TicketAssignments.AsNoTracking()
            .Where(a => a.TechnicianId == technicianId && a.UnassignedAt == null &&
                        !a.Ticket.IsDeleted && OpenStatusIds.Contains(a.Ticket.StatusId))
            .OrderBy(a => a.Ticket.Priority.Level).ThenBy(a => a.Ticket.CreatedAt)
            .Select(a => new TechnicianTicketViewModel
            {
                TicketId = a.TicketId,
                Title = a.Ticket.Title,
                PriorityName = a.Ticket.Priority.Name,
                PriorityLevel = a.Ticket.Priority.Level,
                StatusId = a.Ticket.StatusId,
                StatusName = a.Ticket.StatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : a.Ticket.Status.Name,
                CreatedAt = a.Ticket.CreatedAt,
                AssignedAt = a.AssignedAt,
                ResolutionTargetHours = a.Ticket.Priority.ResolutionTargetHours
            })
            .ToListAsync();

        model.TotalAssigned = await _db.TicketAssignments
            .Where(a => a.TechnicianId == technicianId && !a.Ticket.IsDeleted)
            .Select(a => a.TicketId)
            .Distinct()
            .CountAsync();

        model.ResolutionsRecorded = await _db.TicketUpdates
            .CountAsync(u => u.AuthorId == technicianId &&
                             u.UpdateType == TicketUpdateType.Resolution && !u.Ticket.IsDeleted);

        return model;
    }
}