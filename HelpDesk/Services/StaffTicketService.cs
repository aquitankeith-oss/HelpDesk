using System.Text.RegularExpressions;
using HelpDesk.Data;
using HelpDesk.Models;
using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Services;

public class StaffTicketService : IStaffTicketService
{
    private static readonly Regex TicketNumberPattern =
        new(@"^(?:HD-?)?0*(\d+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly ApplicationDbContext _db;

    public StaffTicketService(ApplicationDbContext db)
    {
        _db = db;
    }

    // ---------- Reading ----------

    public async Task<(IReadOnlyList<StaffTicketListItemViewModel> Items, int TotalCount)> GetTicketsAsync(
        int userId, bool isAdmin, StaffTicketFilter filter)
    {
        var query = _db.SupportTickets.AsNoTracking().Where(t => !t.IsDeleted);

        if (!isAdmin) query = query.Where(t => t.RequesterId != userId);

        // Only administrators may see every ticket.
        if (filter.View == StaffListView.All && !isAdmin)
        {
            filter.View = StaffListView.Queue;
        }

        switch (filter.View)
        {
            case StaffListView.Queue:
                query = query.Where(t => t.StatusId == TicketStatusIds.New &&
                                         !t.Assignments.Any(a => a.UnassignedAt == null));
                break;
            case StaffListView.Mine:
                query = query.Where(t => t.Assignments.Any(a => a.UnassignedAt == null && a.TechnicianId == userId));
                break;
        }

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
                t.Title.Contains(term) || t.Description.Contains(term) ||
                t.Requester.FullName.Contains(term) || t.TicketId == numberMatch);
        }

        if (filter.StatusId is int statusId)
        {
            query = query.Where(t => t.StatusId == statusId);
        }

        if (!isAdmin && filter.OverdueOnly)
        {
            var now = DateTime.UtcNow;
            query = query.Where(t =>
                (t.StatusId == TicketStatusIds.New || t.StatusId == TicketStatusIds.InProgress ||
                 t.StatusId == TicketStatusIds.WaitingForUser) &&
                t.CreatedAt.AddHours(t.Priority.ResolutionTargetHours) < now);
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
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)StaffTicketFilter.PageSize));
        filter.Page = Math.Clamp(filter.Page, 1, pages);

        // The sort choice is an enum, so only these fixed orderings are possible.
        IOrderedQueryable<SupportTicket> ordered = filter.Sort switch
        {
            StaffSortOrder.Newest => query.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.TicketId),
            StaffSortOrder.Oldest => query.OrderBy(t => t.CreatedAt).ThenBy(t => t.TicketId),
            StaffSortOrder.Updated => query.OrderByDescending(t => t.UpdatedAt ?? t.CreatedAt).ThenByDescending(t => t.TicketId),
            StaffSortOrder.Priority => query.OrderBy(t => t.Priority.Level).ThenBy(t => t.CreatedAt),
            _ => filter.View == StaffListView.All
                ? query.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.TicketId)
                : query.OrderBy(t => t.Priority.Level).ThenBy(t => t.CreatedAt)
        };

        var items = await ordered
            .Skip((filter.Page - 1) * StaffTicketFilter.PageSize)
            .Take(StaffTicketFilter.PageSize)
            .Select(t => new StaffTicketListItemViewModel
            {
                TicketId = t.TicketId,
                Title = t.Title,
                RequesterName = t.Requester.FullName,
                DepartmentName = t.Requester.Department.Name,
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

    public async Task<(int Queue, int Mine)> GetCountsAsync(int userId)
    {
        var queue = await _db.SupportTickets.CountAsync(t =>
            !t.IsDeleted && t.RequesterId != userId && t.StatusId == TicketStatusIds.New &&
            !t.Assignments.Any(a => a.UnassignedAt == null));

        var mine = await _db.SupportTickets.CountAsync(t =>
            !t.IsDeleted && t.RequesterId != userId &&
            t.Assignments.Any(a => a.UnassignedAt == null && a.TechnicianId == userId));

        return (queue, mine);
    }

    public async Task<TechnicianDashboardViewModel> GetTechnicianDashboardAsync(int userId)
    {
        // Everything shown is scoped to tickets currently assigned to THIS technician.
        var rows = await _db.SupportTickets.AsNoTracking()
            .Where(t => !t.IsDeleted && t.RequesterId != userId &&
                        t.Assignments.Any(a => a.UnassignedAt == null && a.TechnicianId == userId))
            .Select(t => new StaffDashboardTicketViewModel
            {
                TicketId = t.TicketId,
                Title = t.Title,
                RequesterName = t.Requester.FullName,
                PriorityName = t.Priority.Name,
                PriorityLevel = t.Priority.Level,
                StatusId = t.StatusId,
                StatusName = t.StatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : t.Status.Name,
                CreatedAt = t.CreatedAt,
                LastActivityAt = t.UpdatedAt ?? t.CreatedAt,
                InformationResponseAt = t.Updates
                    .Where(u => u.AuthorId == t.RequesterId && u.UpdateType == TicketUpdateType.Comment
                        && u.OldStatusId == TicketStatusIds.WaitingForUser
                        && u.NewStatusId == TicketStatusIds.InProgress
                        && !t.Updates.Any(later => later.AuthorId != t.RequesterId
                            && later.UpdateId > u.UpdateId))
                    .OrderByDescending(u => u.UpdateId)
                    .Select(u => (DateTime?)u.CreatedAt).FirstOrDefault(),
                ResolutionTargetHours = t.Priority.ResolutionTargetHours
            })
            .ToListAsync();

        var open = rows.Where(r => TicketRules.IsOpenForWork(r.StatusId)).ToList();

        var queuePreview = await _db.SupportTickets.AsNoTracking()
            .Where(t => !t.IsDeleted && t.RequesterId != userId && t.StatusId == TicketStatusIds.New &&
                        !t.Assignments.Any(a => a.UnassignedAt == null))
            .OrderBy(t => t.Priority.Level).ThenBy(t => t.CreatedAt)
            .Take(5)
            .Select(t => new StaffDashboardTicketViewModel
            {
                TicketId = t.TicketId,
                Title = t.Title,
                RequesterName = t.Requester.FullName,
                PriorityName = t.Priority.Name,
                PriorityLevel = t.Priority.Level,
                StatusId = t.StatusId,
                StatusName = t.StatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : t.Status.Name,
                CreatedAt = t.CreatedAt,
                LastActivityAt = t.UpdatedAt ?? t.CreatedAt,
                ResolutionTargetHours = t.Priority.ResolutionTargetHours
            })
            .ToListAsync();

        var queueCount = (await GetCountsAsync(userId)).Queue;

        var since = DateTime.UtcNow.AddDays(-30);
        var resolvedByMe = await _db.TicketUpdates.AsNoTracking()
            .Where(u => u.AuthorId == userId && u.UpdateType == TicketUpdateType.Resolution && u.CreatedAt >= since)
            .Select(u => u.TicketId)
            .Distinct()
            .CountAsync();

        var profile = await _db.TechnicianProfiles.AsNoTracking()
            .Where(p => p.UserId == userId)
            .Select(p => new { p.IsAvailable, p.User.FullName })
            .FirstOrDefaultAsync();

        return new TechnicianDashboardViewModel
        {
            FullName = profile?.FullName ?? string.Empty,
            IsAvailable = profile?.IsAvailable ?? false,
            QueueCount = queueCount,
            AssignedCount = rows.Count,
            InProgressCount = rows.Count(r => r.StatusId == TicketStatusIds.InProgress),
            WaitingCount = rows.Count(r => r.StatusId == TicketStatusIds.WaitingForUser),
            ResolvedAwaitingCount = rows.Count(r => r.StatusId == TicketStatusIds.Resolved),
            HighPriorityCount = open.Count(r => r.PriorityLevel <= 2),
            OverdueCount = open.Count(r => r.IsOverdue),
            ResolvedByMeLast30Days = resolvedByMe,
            InformationResponses = open.Where(r => r.StatusId == TicketStatusIds.InProgress && r.InformationResponseAt.HasValue)
                .OrderByDescending(r => r.InformationResponseAt).ToList(),
            PriorityTickets = open.OrderBy(r => r.PriorityLevel).ThenBy(r => r.CreatedAt).Take(5).ToList(),
            RecentAssignments = rows.OrderByDescending(r => r.LastActivityAt).Take(5).ToList(),
            QueuePreview = queuePreview
        };
    }

    public async Task<StaffTicketDetailsViewModel?> GetDetailsAsync(int userId, bool isAdmin, int ticketId)
    {
        var t = await _db.SupportTickets.AsNoTracking()
            .Where(x => x.TicketId == ticketId && !x.IsDeleted)
            .Select(x => new
            {
                x.TicketId,
                x.RequesterId,
                x.Title,
                x.Description,
                x.CategoryId,
                CategoryName = x.Category.Name,
                x.PriorityId,
                PriorityName = x.Priority.Name,
                PriorityLevel = x.Priority.Level,
                x.Priority.ResolutionTargetHours,
                x.StatusId,
                StatusName = x.StatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : x.Status.Name,
                x.CreatedAt,
                x.UpdatedAt,
                x.ResolvedAt,
                x.ClosedAt,
                RequesterName = x.Requester.FullName,
                RequesterEmail = x.Requester.Email,
                RequesterPhone = x.Requester.PhoneNumber,
                DepartmentName = x.Requester.Department.Name
            })
            .FirstOrDefaultAsync();

        if (t is null || (!isAdmin && t.RequesterId == userId))
        {
            return null;
        }

        var assignments = await _db.TicketAssignments.AsNoTracking()
            .Where(a => a.TicketId == ticketId)
            .OrderBy(a => a.AssignedAt).ThenBy(a => a.AssignmentId)
            .Select(a => new AssignmentHistoryItemViewModel
            {
                TechnicianId = a.TechnicianId,
                TechnicianName = a.Technician.User.FullName,
                AssignedByName = a.AssignedBy.FullName,
                AssignedAt = a.AssignedAt,
                UnassignedAt = a.UnassignedAt,
                Note = a.Note
            })
            .ToListAsync();

        var active = assignments.LastOrDefault(a => a.UnassignedAt == null);

        // Technicians see unassigned New tickets and tickets they have worked on. Administrators see all.
        // Anyone else gets "not found", exactly as if the ticket did not exist.
        if (!isAdmin)
        {
            var visible = assignments.Any(a => a.TechnicianId == userId) ||
                          (t.StatusId == TicketStatusIds.New && active is null);
            if (!visible)
            {
                return null;
            }
        }

        var timeline = await _db.TicketUpdates.AsNoTracking()
            .Where(u => u.TicketId == ticketId)
            .OrderBy(u => u.CreatedAt).ThenBy(u => u.UpdateId)
            .Select(u => new StaffTimelineItemViewModel
            {
                UpdateType = u.UpdateType,
                AuthorName = u.Author.FullName,
                Message = u.Message,
                OldStatus = u.OldStatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : u.OldStatus != null ? u.OldStatus.Name : null,
                NewStatus = u.NewStatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : u.NewStatus != null ? u.NewStatus.Name : null,
                CreatedAt = u.CreatedAt,
                TroubleshootingSteps = u.ResolutionDetail != null ? u.ResolutionDetail.TroubleshootingSteps : null,
                RootCause = u.ResolutionDetail != null ? u.ResolutionDetail.RootCause : null
            })
            .ToListAsync();

        var open = TicketRules.IsOpenForWork(t.StatusId);
        var assignedToMe = active is not null && active.TechnicianId == userId;
        var canWork = open && active is not null && (isAdmin || assignedToMe);
        var inWorkState = t.StatusId == TicketStatusIds.InProgress || t.StatusId == TicketStatusIds.WaitingForUser;

        var canClaim = false;
        if (t.StatusId == TicketStatusIds.New && active is null)
        {
            canClaim = await _db.TechnicianProfiles.AnyAsync(p => p.UserId == userId && p.IsAvailable);
        }

        var latestResolution = t.StatusId == TicketStatusIds.Resolved || t.StatusId == TicketStatusIds.Closed
            ? timeline.LastOrDefault(i => i.UpdateType == TicketUpdateType.Resolution)
            : null;

        return new StaffTicketDetailsViewModel
        {
            TicketId = t.TicketId,
            Title = t.Title,
            Description = t.Description,
            CategoryId = t.CategoryId,
            CategoryName = t.CategoryName,
            PriorityId = t.PriorityId,
            PriorityName = t.PriorityName,
            PriorityLevel = t.PriorityLevel,
            StatusId = t.StatusId,
            StatusName = t.StatusName,
            RequesterName = t.RequesterName,
            RequesterEmail = t.RequesterEmail,
            RequesterPhone = t.RequesterPhone,
            DepartmentName = t.DepartmentName,
            CreatedAt = t.CreatedAt,
            UpdatedAt = t.UpdatedAt,
            ResolvedAt = t.ResolvedAt,
            ClosedAt = t.ClosedAt,
            ResolutionTargetHours = t.ResolutionTargetHours,
            ActiveTechnicianName = (active ?? (t.StatusId == TicketStatusIds.Closed ? assignments.LastOrDefault() : null))?.TechnicianName,
            IsAssignedToMe = assignedToMe,
            Assign = new AssignViewModel { TechnicianId = active?.TechnicianId ?? 0 },

            CanClaim = canClaim,
            CanAssign = isAdmin && open,
            CanWork = canWork,
            CanResolve = assignedToMe && t.StatusId == TicketStatusIds.InProgress,
            CanSetWaiting = assignedToMe && t.StatusId == TicketStatusIds.InProgress,
            CanResume = canWork && t.StatusId == TicketStatusIds.WaitingForUser,
            CanClose = isAdmin && t.StatusId == TicketStatusIds.Resolved,
            CanDelete = isAdmin,

            Timeline = timeline,
            Assignments = assignments,
            LatestResolution = latestResolution,
            Classify = new ClassifyViewModel { CategoryId = t.CategoryId, PriorityId = t.PriorityId }
        };
    }

    public async Task<List<SelectListItem>> GetTechnicianOptionsAsync(int? selectedTechnicianId = null)
    {
        // Keep the current assignee in the list even if they are unavailable for new assignments.
        var rows = await _db.TechnicianProfiles.AsNoTracking()
            .Where(p => (p.IsAvailable && p.User.IsActive) || p.UserId == selectedTechnicianId)
            .OrderBy(p => p.User.FullName)
            .Select(p => new { p.UserId, p.User.FullName })
            .ToListAsync();

        return rows.Select(r => new SelectListItem(r.FullName, r.UserId.ToString())).ToList();
    }

    // ---------- Writing ----------

    public async Task<ServiceResult> ClaimAsync(int userId, int ticketId)
    {
        var loaded = await LoadAsync(ticketId, userId, isAdmin: false);
        if (loaded is null)
        {
            return ServiceResult.Fail("Ticket not found.");
        }

        var (ticket, active) = loaded.Value;

        if (active is not null)
        {
            return ServiceResult.Fail("This ticket has already been taken.");
        }

        if (ticket.StatusId != TicketStatusIds.New)
        {
            return ServiceResult.Fail("Only new tickets can be claimed.");
        }

        if (!await _db.TechnicianProfiles.AnyAsync(p => p.UserId == userId && p.IsAvailable))
        {
            return ServiceResult.Fail("You need an active technician profile to claim tickets.");
        }

        var name = await GetUserNameAsync(userId);
        var now = DateTime.UtcNow;

        _db.TicketAssignments.Add(new TicketAssignment
        {
            TicketId = ticket.TicketId,
            TechnicianId = userId,
            AssignedById = userId,
            AssignedAt = now,
            UnassignedAt = null,
            Note = "Self-claimed from queue"
        });

        _db.TicketUpdates.Add(new TicketUpdate
        {
            TicketId = ticket.TicketId,
            AuthorId = userId,
            UpdateType = TicketUpdateType.Assignment,
            Message = $"Assigned to {name} (self-claimed). Work started.",
            OldStatusId = TicketStatusIds.New,
            NewStatusId = TicketStatusIds.InProgress,
            CreatedAt = now
        });

        ticket.StatusId = TicketStatusIds.InProgress;
        ticket.UpdatedAt = now;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // The unique index on ActiveTicketId rejects a second active assignment:
            // another technician claimed the ticket a moment earlier.
            return ServiceResult.Fail("Someone else just took this ticket.");
        }

        return ServiceResult.Ok(ticket.TicketId);
    }

    public async Task<ServiceResult> AssignAsync(int adminId, int ticketId, int technicianId, string? note)
    {
        var loaded = await LoadAsync(ticketId, adminId, isAdmin: true);
        if (loaded is null)
        {
            return ServiceResult.Fail("Ticket not found.");
        }

        var (ticket, active) = loaded.Value;

        if (ticket.RequesterId == technicianId)
            return ServiceResult.Fail("A technician cannot be assigned their own request.");

        if (!TicketRules.IsOpenForWork(ticket.StatusId))
        {
            return ServiceResult.Fail("Only open tickets can be assigned.");
        }

        var technicianName = await _db.TechnicianProfiles.AsNoTracking()
            .Where(p => p.UserId == technicianId && p.IsAvailable && p.User.IsActive)
            .Select(p => p.User.FullName)
            .FirstOrDefaultAsync();

        if (technicianName is null)
        {
            return ServiceResult.Fail("The selected technician is not available.");
        }

        if (active is not null && active.TechnicianId == technicianId)
        {
            return ServiceResult.Fail("This ticket is already assigned to that technician.");
        }

        var adminName = await GetUserNameAsync(adminId);
        var now = DateTime.UtcNow;

        // Closing the old assignment and opening the new one must both happen, or neither.
        // They are saved separately so MySQL never sees two active rows at once.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        string message;
        if (active is null)
        {
            message = $"Assigned to {technicianName} by {adminName}.";
        }
        else
        {
            var previousName = await GetUserNameAsync(active.TechnicianId);
            message = $"Reassigned from {previousName} to {technicianName} by {adminName}.";
            active.UnassignedAt = now;
            await _db.SaveChangesAsync();
        }

        AddAssignment(
            ticket, technicianId, adminId,
            string.IsNullOrWhiteSpace(note) ? null : note.Trim(), message, now);

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return ServiceResult.Ok(ticket.TicketId);
    }

    private void AddAssignment(
        SupportTicket ticket, int technicianId, int assignedById, string? note, string message, DateTime now)
    {
        _db.TicketAssignments.Add(new TicketAssignment
        {
            TicketId = ticket.TicketId,
            TechnicianId = technicianId,
            AssignedById = assignedById,
            AssignedAt = now,
            UnassignedAt = null,
            Note = note
        });

        var update = new TicketUpdate
        {
            TicketId = ticket.TicketId,
            AuthorId = assignedById,
            UpdateType = TicketUpdateType.Assignment,
            Message = message,
            CreatedAt = now
        };

        if (ticket.StatusId == TicketStatusIds.New)
        {
            update.OldStatusId = TicketStatusIds.New;
            update.NewStatusId = TicketStatusIds.InProgress;
            ticket.StatusId = TicketStatusIds.InProgress;
        }

        ticket.UpdatedAt = now;
        _db.TicketUpdates.Add(update);
    }

    public async Task<ServiceResult> SetStatusAsync(
        int userId, bool isAdmin, int ticketId, int newStatusId, string? explanation)
    {
        var note = explanation?.Trim();
        if (newStatusId == TicketStatusIds.WaitingForUser && string.IsNullOrWhiteSpace(note))
            return ServiceResult.Fail("Explain what information you need from the requester.");
        if (note is { Length: > 1000 })
        {
            return ServiceResult.Fail("The explanation cannot exceed 1000 characters.");
        }

        var loaded = await LoadAsync(ticketId, userId, isAdmin);
        if (loaded is null)
        {
            return ServiceResult.Fail("Ticket not found.");
        }

        var (ticket, active) = loaded.Value;

        // Only the currently assigned technician may request information from the requester.
        // Administrators may still resume work or perform other permitted ticket-management actions.
        if (newStatusId == TicketStatusIds.WaitingForUser &&
            (active is null || active.TechnicianId != userId))
        {
            return ServiceResult.Fail("Only the technician currently assigned to this ticket can request information.");
        }

        var error = CheckCanWork(ticket, active, userId, isAdmin);
        if (error is not null)
        {
            return ServiceResult.Fail(error);
        }

        if (!TicketRules.IsAllowedStaffStatusChange(ticket.StatusId, newStatusId))
        {
            return ServiceResult.Fail("That status change is not allowed.");
        }

        var names = await _db.TicketStatuses.AsNoTracking()
            .Where(s => s.StatusId == ticket.StatusId || s.StatusId == newStatusId)
            .ToDictionaryAsync(s => s.StatusId, s => s.StatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : s.Name);

        var now = DateTime.UtcNow;
        var message = $"Status changed from {names[ticket.StatusId]} to {names[newStatusId]}.";
        if (!string.IsNullOrWhiteSpace(note))
        {
            message += $" {note}";
        }

        _db.TicketUpdates.Add(new TicketUpdate
        {
            TicketId = ticket.TicketId,
            AuthorId = userId,
            UpdateType = TicketUpdateType.StatusChange,
            Message = message,
            OldStatusId = ticket.StatusId,
            NewStatusId = newStatusId,
            CreatedAt = now
        });

        ticket.StatusId = newStatusId;
        ticket.UpdatedAt = now;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok(ticket.TicketId);
    }

    public async Task<ServiceResult> AddMessageAsync(
        int userId, bool isAdmin, int ticketId, string message, StaffMessageKind kind)
    {
        var text = message?.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            return ServiceResult.Fail("Please enter a message.");
        }

        var loaded = await LoadAsync(ticketId, userId, isAdmin);
        if (loaded is null)
        {
            return ServiceResult.Fail("Ticket not found.");
        }

        var (ticket, active) = loaded.Value;

        var error = CheckCanWork(ticket, active, userId, isAdmin);
        if (error is not null)
        {
            return ServiceResult.Fail(error);
        }

        // Troubleshooting notes and diagnostic findings are internal notes with a label.
        var (type, labelled) = kind switch
        {
            StaffMessageKind.Troubleshooting => (TicketUpdateType.InternalNote, $"Troubleshooting note: {text}"),
            StaffMessageKind.Diagnostic => (TicketUpdateType.InternalNote, $"Diagnostic finding: {text}"),
            _ => (TicketUpdateType.Comment, text)
        };

        var now = DateTime.UtcNow;

        _db.TicketUpdates.Add(new TicketUpdate
        {
            TicketId = ticket.TicketId,
            AuthorId = userId,
            UpdateType = type,
            Message = labelled,
            CreatedAt = now
        });

        ticket.UpdatedAt = now;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok(ticket.TicketId);
    }

    public async Task<ServiceResult> ResolveAsync(int userId, bool isAdmin, int ticketId, ResolveViewModel model)
    {
        var steps = model.TroubleshootingSteps?.Trim();
        var description = model.Message?.Trim();
        var rootCause = string.IsNullOrWhiteSpace(model.RootCause) ? null : model.RootCause.Trim();

        if (string.IsNullOrWhiteSpace(steps) || steps.Length < 10)
        {
            return ServiceResult.Fail("Please record the troubleshooting steps you took (at least 10 characters).");
        }

        if (string.IsNullOrWhiteSpace(description) || description.Length < 10)
        {
            return ServiceResult.Fail("Please describe how the problem was resolved (at least 10 characters).");
        }

        if (rootCause is { Length: > 1000 })
        {
            return ServiceResult.Fail("The root cause cannot exceed 1000 characters.");
        }

        var loaded = await LoadAsync(ticketId, userId, isAdmin);
        if (loaded is null)
        {
            return ServiceResult.Fail("Ticket not found.");
        }

        var (ticket, active) = loaded.Value;

        // Only the currently assigned technician may submit a resolution.
        // Administrators can assign/reassign tickets and close resolved tickets, but
        // cannot record a resolution on behalf of the assigned technician.
        if (active is null)
        {
            return ServiceResult.Fail("This ticket must be assigned before it can be resolved.");
        }

        if (active.TechnicianId != userId)
        {
            return ServiceResult.Fail("Only the technician currently assigned to this ticket can resolve it.");
        }

        if (!TicketRules.IsOpenForWork(ticket.StatusId))
        {
            return ServiceResult.Fail("This ticket is no longer open for work.");
        }

        if (ticket.StatusId != TicketStatusIds.InProgress)
        {
            return ServiceResult.Fail("Only tickets that are in progress can be resolved.");
        }

        var now = DateTime.UtcNow;

        // One Resolution timeline row plus its structured detail, saved together in a single save.
        // Date and technician come from the update row (CreatedAt, AuthorId).
        _db.TicketUpdates.Add(new TicketUpdate
        {
            TicketId = ticket.TicketId,
            AuthorId = userId,
            UpdateType = TicketUpdateType.Resolution,
            Message = description,
            OldStatusId = ticket.StatusId,
            NewStatusId = TicketStatusIds.Resolved,
            CreatedAt = now,
            ResolutionDetail = new TicketResolution
            {
                TroubleshootingSteps = steps,
                RootCause = rootCause
            }
        });

        ticket.StatusId = TicketStatusIds.Resolved;
        ticket.ResolvedAt = now;
        ticket.UpdatedAt = now;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok(ticket.TicketId);
    }

    public async Task<ServiceResult> UpdateClassificationAsync(
        int userId, bool isAdmin, int ticketId, int categoryId, int priorityId)
    {
        var loaded = await LoadAsync(ticketId, userId, isAdmin);
        if (loaded is null)
        {
            return ServiceResult.Fail("Ticket not found.");
        }

        var (ticket, active) = loaded.Value;

        var error = CheckCanWork(ticket, active, userId, isAdmin);
        if (error is not null)
        {
            return ServiceResult.Fail(error);
        }

        var newCategory = await _db.TicketCategories.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CategoryId == categoryId && c.IsActive);
        var newPriority = await _db.TicketPriorities.AsNoTracking()
            .FirstOrDefaultAsync(p => p.PriorityId == priorityId);

        if (newCategory is null || newPriority is null)
        {
            return ServiceResult.Fail("Please select a valid category and priority.");
        }

        var now = DateTime.UtcNow;
        var changed = false;

        if (ticket.CategoryId != categoryId)
        {
            var oldName = await _db.TicketCategories.AsNoTracking()
                .Where(c => c.CategoryId == ticket.CategoryId).Select(c => c.Name).FirstAsync();

            _db.TicketUpdates.Add(new TicketUpdate
            {
                TicketId = ticket.TicketId,
                AuthorId = userId,
                UpdateType = TicketUpdateType.CategoryChange,
                Message = $"Category changed from {oldName} to {newCategory.Name}.",
                CreatedAt = now
            });
            ticket.CategoryId = categoryId;
            changed = true;
        }

        if (ticket.PriorityId != priorityId)
        {
            var oldName = await _db.TicketPriorities.AsNoTracking()
                .Where(p => p.PriorityId == ticket.PriorityId).Select(p => p.Name).FirstAsync();

            _db.TicketUpdates.Add(new TicketUpdate
            {
                TicketId = ticket.TicketId,
                AuthorId = userId,
                UpdateType = TicketUpdateType.PriorityChange,
                Message = $"Priority changed from {oldName} to {newPriority.Name}.",
                CreatedAt = now
            });
            ticket.PriorityId = priorityId;
            changed = true;
        }

        if (!changed)
        {
            return ServiceResult.Fail("No changes to save.");
        }

        ticket.UpdatedAt = now;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok(ticket.TicketId);
    }

    public async Task<ServiceResult> CloseAsync(int adminId, int ticketId)
    {
        var loaded = await LoadAsync(ticketId, adminId, isAdmin: true);
        if (loaded is null)
        {
            return ServiceResult.Fail("Ticket not found.");
        }

        var (ticket, active) = loaded.Value;

        if (ticket.StatusId != TicketStatusIds.Resolved)
        {
            return ServiceResult.Fail("Only resolved tickets can be closed.");
        }

        TicketLifecycle.Close(_db, ticket, active, adminId, "Closed by an administrator.");
        await _db.SaveChangesAsync();

        return ServiceResult.Ok(ticket.TicketId);
    }

    // Soft delete: the row stays in the database with who and when. Every list and detail query hides it.
    public async Task<ServiceResult> DeleteTicketAsync(int adminId, int ticketId)
    {
        var loaded = await LoadAsync(ticketId, adminId, isAdmin: true);
        if (loaded is null)
        {
            return ServiceResult.Fail("Ticket not found.");
        }

        var (ticket, _) = loaded.Value;
        var now = DateTime.UtcNow;

        ticket.IsDeleted = true;
        ticket.DeletedAt = now;
        ticket.DeletedById = adminId;
        ticket.UpdatedAt = now;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok(ticket.TicketId);
    }

    public async Task<ServiceResult> RestoreTicketAsync(int adminId, int ticketId)
    {
        var ticket = await _db.SupportTickets.FirstOrDefaultAsync(t => t.TicketId == ticketId && t.IsDeleted);
        if (ticket is null)
        {
            return ServiceResult.Fail("Deleted ticket not found.");
        }

        ticket.IsDeleted = false;
        ticket.DeletedAt = null;
        ticket.DeletedById = null;
        ticket.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok(ticket.TicketId);
    }

    public async Task<IReadOnlyList<DeletedTicketItemViewModel>> GetDeletedTicketsAsync() =>
        await _db.SupportTickets.AsNoTracking()
            .Where(t => t.IsDeleted)
            .OrderByDescending(t => t.DeletedAt)
            .Take(100)
            .Select(t => new DeletedTicketItemViewModel
            {
                TicketId = t.TicketId,
                Title = t.Title,
                RequesterName = t.Requester.FullName,
                StatusName = t.StatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : t.Status.Name,
                DeletedAt = t.DeletedAt,
                DeletedByName = t.DeletedBy != null ? t.DeletedBy.FullName : null
            })
            .ToListAsync();

    public Task<DeletedTicketDetailsViewModel?> GetDeletedTicketAsync(int ticketId) =>
        _db.SupportTickets.AsNoTracking()
            .Where(t => t.TicketId == ticketId && t.IsDeleted)
            .Select(t => new DeletedTicketDetailsViewModel
            {
                TicketId = t.TicketId,
                Title = t.Title,
                Description = t.Description,
                RequesterName = t.Requester.FullName,
                CategoryName = t.Category.Name,
                PriorityName = t.Priority.Name,
                PriorityLevel = t.Priority.Level,
                StatusName = t.StatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : t.Status.Name,
                CreatedAt = t.CreatedAt,
                DeletedAt = t.DeletedAt,
                DeletedByName = t.DeletedBy != null ? t.DeletedBy.FullName : null,
                Updates = t.Updates
                    .OrderBy(u => u.CreatedAt).ThenBy(u => u.UpdateId)
                    .Select(u => new DeletedTicketUpdateViewModel
                    {
                        UpdateType = u.UpdateType,
                        AuthorName = u.Author.FullName,
                        Message = u.Message,
                        CreatedAt = u.CreatedAt
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

    // ---------- Helpers ----------

    // Loads the ticket (tracked) and its active assignment, but only if this user may see it.
    private async Task<(SupportTicket Ticket, TicketAssignment? Active)?> LoadAsync(
        int ticketId, int userId, bool isAdmin)
    {
        var ticket = await _db.SupportTickets.FirstOrDefaultAsync(t => t.TicketId == ticketId && !t.IsDeleted);
        if (ticket is null || (!isAdmin && ticket.RequesterId == userId))
        {
            return null;
        }

        var active = await _db.TicketAssignments
            .FirstOrDefaultAsync(a => a.TicketId == ticketId && a.UnassignedAt == null);

        if (!isAdmin)
        {
            var visible = await _db.TicketAssignments.AnyAsync(a => a.TicketId == ticketId && a.TechnicianId == userId)
                          || (ticket.StatusId == TicketStatusIds.New && active is null);
            if (!visible)
            {
                return null;
            }
        }

        return (ticket, active);
    }

    // Working on a ticket requires: it is open, someone owns it, and that someone is you (or you are an admin).
    private static string? CheckCanWork(SupportTicket ticket, TicketAssignment? active, int userId, bool isAdmin)
    {
        if (!TicketRules.IsOpenForWork(ticket.StatusId))
        {
            return "This ticket is no longer open for work.";
        }

        if (active is null)
        {
            return "Claim or assign this ticket first.";
        }

        if (!isAdmin && active.TechnicianId != userId)
        {
            return "This ticket is assigned to another technician.";
        }

        return null;
    }

    private Task<string> GetUserNameAsync(int userId) =>
        _db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.FullName).FirstAsync();
}