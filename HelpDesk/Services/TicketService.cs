using System.Text.RegularExpressions;
using HelpDesk.Data;
using HelpDesk.Models;
using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Services;

public class TicketService : ITicketService
{
    // Matches "123", "HD-000123", or "hd123" so users can search by ticket number.
    private static readonly Regex TicketNumberPattern =
        new(@"^(?:HD-?)?0*(\d+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly ApplicationDbContext _db;

    public TicketService(ApplicationDbContext db)
    {
        _db = db;
    }

    // ---------- Reading ----------

    public async Task<(IReadOnlyList<TicketListItemViewModel> Items, int TotalCount)> GetMyTicketsAsync(
    int userId, TicketListFilter filter)
    {
        // Always scoped to the logged-in requester: users can never list other people's tickets.
        var query = _db.SupportTickets.AsNoTracking()
            .Where(t => t.RequesterId == userId && !t.IsDeleted);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();

            int? numberMatch = null;
            var match = TicketNumberPattern.Match(term);
            if (match.Success && int.TryParse(match.Groups[1].Value, out var parsed))
            {
                numberMatch = parsed;
            }

            query = query.Where(t =>
                t.Title.Contains(term) || t.Description.Contains(term) || t.TicketId == numberMatch);
        }

        if (filter.StatusId is int statusId)
        {
            query = query.Where(t => t.StatusId == statusId);
        }

        if (filter.CategoryId is int categoryId)
        {
            query = query.Where(t => t.CategoryId == categoryId);
        }

        if (filter.PriorityId is int priorityId)
        {
            query = query.Where(t => t.PriorityId == priorityId);
        }

        var total = await query.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)TicketListFilter.PageSize));
        filter.Page = Math.Clamp(filter.Page, 1, pages);

        // The sort choice is an enum, so only these fixed orderings are possible.
        IOrderedQueryable<SupportTicket> ordered = filter.Sort switch
        {
            TicketSortOrder.Oldest => query.OrderBy(t => t.CreatedAt).ThenBy(t => t.TicketId),
            TicketSortOrder.Updated => query.OrderByDescending(t => t.UpdatedAt ?? t.CreatedAt).ThenByDescending(t => t.TicketId),
            TicketSortOrder.Priority => query.OrderBy(t => t.Priority.Level).ThenByDescending(t => t.CreatedAt),
            TicketSortOrder.Status => query.OrderBy(t => t.Status.SortOrder).ThenByDescending(t => t.CreatedAt),
            TicketSortOrder.Title => query.OrderBy(t => t.Title).ThenByDescending(t => t.TicketId),
            _ => query.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.TicketId)
        };

        var items = await ordered
            .Skip((filter.Page - 1) * TicketListFilter.PageSize)
            .Take(TicketListFilter.PageSize)
            .Select(t => new TicketListItemViewModel
            {
                TicketId = t.TicketId,
                Title = t.Title,
                CategoryName = t.Category.Name,
                PriorityName = t.Priority.Name,
                PriorityLevel = t.Priority.Level,
                StatusId = t.StatusId,
                StatusName = t.StatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : t.Status.Name,
                TechnicianName = t.Assignments
                    .Where(a => a.UnassignedAt == null || t.StatusId == TicketStatusIds.Closed)
                    .OrderByDescending(a => a.UnassignedAt == null)
                    .ThenByDescending(a => a.AssignedAt)
                    .ThenByDescending(a => a.AssignmentId)
                    .Select(a => a.Technician.User.FullName)
                    .FirstOrDefault(),
                CreatedAt = t.CreatedAt,
                ResolutionTargetHours = t.Priority.ResolutionTargetHours
            })
            .ToListAsync();

        return (items, total);
    }

    public async Task<TicketDetailsViewModel?> GetMyTicketDetailsAsync(int userId, int ticketId)
    {
        var ticket = await _db.SupportTickets.AsNoTracking()
            .Where(t => t.TicketId == ticketId && t.RequesterId == userId && !t.IsDeleted)
            .Select(t => new
            {
                t.TicketId,
                t.Title,
                t.Description,
                t.CategoryId,
                CategoryName = t.Category.Name,
                t.PriorityId,
                PriorityName = t.Priority.Name,
                PriorityLevel = t.Priority.Level,
                t.Priority.ResolutionTargetHours,
                t.StatusId,
                StatusName = t.StatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : t.Status.Name,
                t.CreatedAt,
                t.UpdatedAt,
                t.ResolvedAt,
                t.ClosedAt,
                TechnicianName = t.Assignments
                    .Where(a => a.UnassignedAt == null || t.StatusId == TicketStatusIds.Closed)
                    .OrderByDescending(a => a.UnassignedAt == null)
                    .ThenByDescending(a => a.AssignedAt)
                    .ThenByDescending(a => a.AssignmentId)
                    .Select(a => a.Technician.User.FullName)
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync();

        if (ticket is null)
        {
            return null; // not found OR not yours: the caller cannot tell the difference
        }

        // Internal notes are never loaded for requesters.
        var timeline = await _db.TicketUpdates.AsNoTracking()
            .Where(u => u.TicketId == ticketId && u.UpdateType != TicketUpdateType.InternalNote)
            .OrderBy(u => u.CreatedAt).ThenBy(u => u.UpdateId)
            .Select(u => new TimelineItemViewModel
            {
                UpdateId = u.UpdateId,
                NewStatusId = u.NewStatusId,
                UpdateType = u.UpdateType,
                AuthorName = u.Author.FullName,
                IsFromRequester = u.AuthorId == userId,
                Message = u.Message,
                OldStatus = u.OldStatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : u.OldStatus != null ? u.OldStatus.Name : null,
                NewStatus = u.NewStatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : u.NewStatus != null ? u.NewStatus.Name : null,
                CreatedAt = u.CreatedAt,
                RootCause = u.UpdateType == TicketUpdateType.Resolution && u.ResolutionDetail != null
                    ? u.ResolutionDetail.RootCause
                    : null
            })
            .ToListAsync();

        // Once a ticket is Resolved or Closed, the latest resolution entry gets its own panel.
        var resolution = ticket.StatusId == TicketStatusIds.Resolved || ticket.StatusId == TicketStatusIds.Closed
            ? timeline.LastOrDefault(t => t.UpdateType == TicketUpdateType.Resolution)
            : null;

        var isEditable = ticket.StatusId == TicketStatusIds.New && ticket.TechnicianName is null;

        return new TicketDetailsViewModel
        {
            TicketId = ticket.TicketId,
            Title = ticket.Title,
            Description = ticket.Description,
            CategoryId = ticket.CategoryId,
            CategoryName = ticket.CategoryName,
            PriorityId = ticket.PriorityId,
            PriorityName = ticket.PriorityName,
            PriorityLevel = ticket.PriorityLevel,
            StatusId = ticket.StatusId,
            StatusName = ticket.StatusName,
            CreatedAt = ticket.CreatedAt,
            UpdatedAt = ticket.UpdatedAt,
            ResolvedAt = ticket.ResolvedAt,
            ClosedAt = ticket.ClosedAt,
            ResolutionTargetHours = ticket.ResolutionTargetHours,
            AssignedTechnicianName = ticket.TechnicianName,
            CanEdit = isEditable,
            CanComment = TicketRules.IsOpenForWork(ticket.StatusId),
            CanRespondToResolution = ticket.StatusId == TicketStatusIds.Resolved,
            Resolution = resolution,
            InformationRequest = ticket.StatusId == TicketStatusIds.WaitingForUser
                ? timeline.LastOrDefault(t => t.UpdateType == TicketUpdateType.StatusChange && t.NewStatusId == TicketStatusIds.WaitingForUser && !t.IsFromRequester)
                : null,
            Timeline = timeline
        };
    }

    // ---------- Writing ----------

    public async Task<ServiceResult> CreateTicketAsync(int userId, CreateTicketViewModel model)
    {
        if (!await (from userRole in _db.UserRoles
                    join role in _db.Roles on userRole.RoleId equals role.Id
                    join user in _db.Users on userRole.UserId equals user.Id
                    where user.Id == userId && user.IsActive && (role.Name == RoleNames.Employee || role.Name == RoleNames.Technician || role.Name == RoleNames.Administrator)
                    select userRole).AnyAsync())
        {
            return ServiceResult.Fail("Only active employees, technicians, and administrators may submit tickets.");
        }

        if (!await _db.TicketCategories.AnyAsync(c => c.CategoryId == model.CategoryId && c.IsActive))
        {
            return ServiceResult.Fail("Please select a valid category.");
        }

        if (!await _db.TicketPriorities.AnyAsync(p => p.PriorityId == model.PriorityId))
        {
            return ServiceResult.Fail("Please select a valid priority.");
        }

        // The requester, status, and dates are set here, never taken from the form.
        var ticket = new SupportTicket
        {
            Title = model.Title.Trim(),
            Description = model.Description.Trim(),
            RequesterId = userId,
            CategoryId = model.CategoryId,
            PriorityId = model.PriorityId,
            StatusId = TicketStatusIds.New,
            CreatedAt = DateTime.UtcNow
        };

        _db.SupportTickets.Add(ticket);
        await _db.SaveChangesAsync();

        return ServiceResult.Ok(ticket.TicketId);
    }

    public async Task<ServiceResult> UpdateTicketAsync(int userId, EditTicketViewModel model)
    {
        var ticket = await FindOwnTicketAsync(userId, model.TicketId);
        if (ticket is null)
        {
            return ServiceResult.Fail("Ticket not found.");
        }

        if (!await IsEditableAsync(ticket))
        {
            return ServiceResult.Fail("This ticket can no longer be edited because IT has started working on it.");
        }

        var now = DateTime.UtcNow;

        // Category and priority changes are recorded in the timeline (readable text snapshot).
        if (ticket.CategoryId != model.CategoryId)
        {
            var newCategory = await _db.TicketCategories.AsNoTracking()
                .FirstOrDefaultAsync(c => c.CategoryId == model.CategoryId && c.IsActive);
            if (newCategory is null)
            {
                return ServiceResult.Fail("Please select a valid category.");
            }

            var oldName = await _db.TicketCategories.AsNoTracking()
                .Where(c => c.CategoryId == ticket.CategoryId)
                .Select(c => c.Name).FirstAsync();

            _db.TicketUpdates.Add(new TicketUpdate
            {
                TicketId = ticket.TicketId,
                AuthorId = userId,
                UpdateType = TicketUpdateType.CategoryChange,
                Message = $"Category changed from {oldName} to {newCategory.Name}.",
                CreatedAt = now
            });
            ticket.CategoryId = newCategory.CategoryId;
        }

        if (ticket.PriorityId != model.PriorityId)
        {
            var newPriority = await _db.TicketPriorities.AsNoTracking()
                .FirstOrDefaultAsync(p => p.PriorityId == model.PriorityId);
            if (newPriority is null)
            {
                return ServiceResult.Fail("Please select a valid priority.");
            }

            var oldName = await _db.TicketPriorities.AsNoTracking()
                .Where(p => p.PriorityId == ticket.PriorityId)
                .Select(p => p.Name).FirstAsync();

            _db.TicketUpdates.Add(new TicketUpdate
            {
                TicketId = ticket.TicketId,
                AuthorId = userId,
                UpdateType = TicketUpdateType.PriorityChange,
                Message = $"Priority changed from {oldName} to {newPriority.Name}.",
                CreatedAt = now
            });
            ticket.PriorityId = newPriority.PriorityId;
        }

        ticket.Title = model.Title.Trim();
        ticket.Description = model.Description.Trim();
        ticket.UpdatedAt = now;

        await _db.SaveChangesAsync(); // one save = all changes succeed or none do
        return ServiceResult.Ok(ticket.TicketId);
    }

    public async Task<ServiceResult> CancelTicketAsync(int userId, int ticketId)
    {
        var ticket = await FindOwnTicketAsync(userId, ticketId);
        if (ticket is null)
        {
            return ServiceResult.Fail("Ticket not found.");
        }

        if (!await IsEditableAsync(ticket))
        {
            return ServiceResult.Fail("This ticket can no longer be cancelled because IT has started working on it.");
        }

        var now = DateTime.UtcNow;

        _db.TicketUpdates.Add(new TicketUpdate
        {
            TicketId = ticket.TicketId,
            AuthorId = userId,
            UpdateType = TicketUpdateType.StatusChange,
            Message = "Ticket cancelled by the requester.",
            OldStatusId = ticket.StatusId,
            NewStatusId = TicketStatusIds.Cancelled,
            CreatedAt = now
        });

        ticket.StatusId = TicketStatusIds.Cancelled;
        ticket.UpdatedAt = now;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok(ticket.TicketId);
    }

    public async Task<ServiceResult> AddCommentAsync(int userId, int ticketId, string message, int? informationRequestId = null)
    {
        if (string.IsNullOrWhiteSpace(message) || message.Trim().Length < 2 || message.Length > 2000)
        {
            return ServiceResult.Fail("Please enter a comment.");
        }

        var ticket = await FindOwnTicketAsync(userId, ticketId);
        if (ticket is null)
        {
            return ServiceResult.Fail("Ticket not found.");
        }

        if (!TicketRules.IsOpenForWork(ticket.StatusId))
        {
            return ServiceResult.Fail("Comments are closed on this ticket.");
        }

        if (informationRequestId.HasValue)
        {
            var latestRequestId = await _db.TicketUpdates.AsNoTracking()
                .Where(u => u.TicketId == ticketId && u.UpdateType == TicketUpdateType.StatusChange
                    && u.NewStatusId == TicketStatusIds.WaitingForUser && u.AuthorId != userId)
                .OrderByDescending(u => u.CreatedAt).ThenByDescending(u => u.UpdateId)
                .Select(u => (int?)u.UpdateId).FirstOrDefaultAsync();
            if (ticket.StatusId != TicketStatusIds.WaitingForUser || latestRequestId != informationRequestId)
                return ServiceResult.Fail("This information request is no longer pending. Please review the latest updates.");
        }

        var now = DateTime.UtcNow;
        var update = new TicketUpdate
        {
            TicketId = ticket.TicketId,
            AuthorId = userId,
            UpdateType = TicketUpdateType.Comment,
            Message = informationRequestId.HasValue ? "Response to information request: " + message.Trim() : message.Trim(),
            CreatedAt = now
        };

        // A reply to a technician's question puts the ticket back In Progress,
        // recorded in the same timeline row (design: status pair on the update).
        if (ticket.StatusId == TicketStatusIds.WaitingForUser)
        {
            update.OldStatusId = TicketStatusIds.WaitingForUser;
            update.NewStatusId = TicketStatusIds.InProgress;
            ticket.StatusId = TicketStatusIds.InProgress;
        }

        ticket.UpdatedAt = now;
        _db.TicketUpdates.Add(update);
        await _db.SaveChangesAsync();

        return ServiceResult.Ok(ticket.TicketId);
    }

    public async Task<ServiceResult> ConfirmResolutionAsync(int userId, int ticketId)
    {
        var ticket = await FindOwnTicketAsync(userId, ticketId);
        if (ticket is null)
        {
            return ServiceResult.Fail("Ticket not found.");
        }

        if (ticket.StatusId != TicketStatusIds.Resolved)
        {
            return ServiceResult.Fail("Only resolved tickets can be confirmed.");
        }

        var active = await _db.TicketAssignments
            .FirstOrDefaultAsync(a => a.TicketId == ticketId && a.UnassignedAt == null);

        TicketLifecycle.Close(_db, ticket, active, userId, "Requester confirmed the problem is fixed.");
        await _db.SaveChangesAsync();

        return ServiceResult.Ok(ticket.TicketId);
    }

    public async Task<ServiceResult> ReopenAsync(int userId, int ticketId, string? reason)
    {
        var text = reason?.Trim();
        if (string.IsNullOrWhiteSpace(text) || text.Length < 2 || text.Length > 2000)
        {
            return ServiceResult.Fail("Please tell us what is still wrong (2 to 2000 characters).");
        }

        var ticket = await FindOwnTicketAsync(userId, ticketId);
        if (ticket is null)
        {
            return ServiceResult.Fail("Ticket not found.");
        }

        if (ticket.StatusId != TicketStatusIds.Resolved)
        {
            return ServiceResult.Fail("Only resolved tickets can be reopened.");
        }

        var now = DateTime.UtcNow;

        // One timeline row carries both the explanation and the status change.
        _db.TicketUpdates.Add(new TicketUpdate
        {
            TicketId = ticket.TicketId,
            AuthorId = userId,
            UpdateType = TicketUpdateType.Comment,
            Message = $"Ticket reopened by the requester: {text}",
            OldStatusId = TicketStatusIds.Resolved,
            NewStatusId = TicketStatusIds.InProgress,
            CreatedAt = now
        });

        ticket.StatusId = TicketStatusIds.InProgress;
        ticket.ResolvedAt = null;
        ticket.UpdatedAt = now;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok(ticket.TicketId);
    }

    public async Task<EmployeeDashboardViewModel> GetDashboardAsync(int userId)
    {
        // Every query starts from the logged-in employee's own, non-deleted tickets.
        var mine = _db.SupportTickets.AsNoTracking()
            .Where(t => t.RequesterId == userId && !t.IsDeleted);

        var counts = await mine
            .GroupBy(t => t.StatusId)
            .Select(g => new { StatusId = g.Key, Count = g.Count() })
            .ToListAsync();

        int CountOf(params int[] statusIds) =>
            counts.Where(c => statusIds.Contains(c.StatusId)).Sum(c => c.Count);

        var recent = await mine
            .OrderByDescending(t => t.UpdatedAt ?? t.CreatedAt)
            .ThenByDescending(t => t.TicketId)
            .Take(5)
            .Select(t => new DashboardTicketViewModel
            {
                TicketId = t.TicketId,
                Title = t.Title,
                StatusId = t.StatusId,
                StatusName = t.StatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : t.Status.Name,
                TechnicianName = t.Assignments
                    .Where(a => a.UnassignedAt == null || t.StatusId == TicketStatusIds.Closed)
                    .OrderByDescending(a => a.UnassignedAt == null)
                    .ThenByDescending(a => a.AssignedAt)
                    .ThenByDescending(a => a.AssignmentId)
                    .Select(a => a.Technician.User.FullName)
                    .FirstOrDefault(),
                LastActivityAt = t.UpdatedAt ?? t.CreatedAt
            })
            .ToListAsync();

        // Tickets where the ball is in the employee's court
        var attention = await mine
            .Where(t => t.StatusId == TicketStatusIds.WaitingForUser || t.StatusId == TicketStatusIds.Resolved)
            .OrderByDescending(t => t.UpdatedAt ?? t.CreatedAt)
            .Take(10)
            .Select(t => new DashboardTicketViewModel
            {
                TicketId = t.TicketId,
                Title = t.Title,
                StatusId = t.StatusId,
                StatusName = t.StatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : t.Status.Name,
                LastActivityAt = t.UpdatedAt ?? t.CreatedAt
            })
            .ToListAsync();

        var fullName = await _db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync() ?? string.Empty;

        return new EmployeeDashboardViewModel
        {
            FullName = fullName,
            TotalCount = counts.Sum(c => c.Count),
            OpenCount = CountOf(TicketStatusIds.New),
            InProgressCount = CountOf(TicketStatusIds.InProgress, TicketStatusIds.WaitingForUser),
            WaitingForUserCount = CountOf(TicketStatusIds.WaitingForUser),
            ResolvedCount = CountOf(TicketStatusIds.Resolved),
            ClosedOrCancelledCount = CountOf(TicketStatusIds.Closed, TicketStatusIds.Cancelled),
            NeedsAttention = attention,
            RecentTickets = recent
        };
    }

    // ---------- Dropdown data ----------

    public async Task<List<SelectListItem>> GetCategoryOptionsAsync()
    {
        var rows = await _db.TicketCategories.AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Select(c => new { c.CategoryId, c.Name })
            .ToListAsync();

        return rows.Select(r => new SelectListItem(r.Name, r.CategoryId.ToString())).ToList();
    }

    public async Task<List<SelectListItem>> GetPriorityOptionsAsync()
    {
        var rows = await _db.TicketPriorities.AsNoTracking()
            .OrderBy(p => p.Level)
            .Select(p => new { p.PriorityId, p.Name })
            .ToListAsync();

        return rows.Select(r => new SelectListItem(r.Name, r.PriorityId.ToString())).ToList();
    }

    public async Task<List<SelectListItem>> GetStatusOptionsAsync()
    {
        var rows = await _db.TicketStatuses.AsNoTracking()
            .OrderBy(s => s.SortOrder)
            .Select(s => new { s.StatusId, s.Name })
            .ToListAsync();

        return rows.Select(r => new SelectListItem(r.StatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : r.Name, r.StatusId.ToString())).ToList();
    }

    // ---------- Helpers ----------

    // Every write starts here: the ticket must belong to this user and not be deleted.
    private Task<SupportTicket?> FindOwnTicketAsync(int userId, int ticketId) =>
        _db.SupportTickets.FirstOrDefaultAsync(t =>
            t.TicketId == ticketId && t.RequesterId == userId && !t.IsDeleted);

    // Editable or cancellable only while still New and not picked up by a technician.
    private async Task<bool> IsEditableAsync(SupportTicket ticket) =>
        ticket.StatusId == TicketStatusIds.New &&
        !await _db.TicketAssignments.AnyAsync(a => a.TicketId == ticket.TicketId && a.UnassignedAt == null);
}