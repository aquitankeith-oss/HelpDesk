using HelpDesk.Data;
using HelpDesk.Models;
using HelpDesk.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Services;

public class PriorityService : IPriorityService
{
    private static readonly int[] OpenStatusIds =
    {
        TicketStatusIds.New, TicketStatusIds.InProgress, TicketStatusIds.WaitingForUser
    };

    private readonly ApplicationDbContext _db;

    public PriorityService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<List<PriorityListItemViewModel>> GetAllAsync() =>
        _db.TicketPriorities.AsNoTracking()
            .OrderBy(p => p.Level)
            .Select(p => new PriorityListItemViewModel
            {
                PriorityId = p.PriorityId,
                Name = p.Name,
                Level = p.Level,
                ResolutionTargetHours = p.ResolutionTargetHours,
                TicketCount = p.Tickets.Count(t => !t.IsDeleted),
                OpenCount = p.Tickets.Count(t => !t.IsDeleted && OpenStatusIds.Contains(t.StatusId))
            })
            .ToListAsync();

    public Task<PriorityFormViewModel?> GetAsync(int id) =>
        _db.TicketPriorities.AsNoTracking()
            .Where(p => p.PriorityId == id)
            .Select(p => new PriorityFormViewModel
            {
                PriorityId = p.PriorityId,
                Level = p.Level,
                Name = p.Name,
                ResolutionTargetHours = p.ResolutionTargetHours
            })
            .FirstOrDefaultAsync();

    public async Task<ServiceResult> UpdateAsync(PriorityFormViewModel model)
    {
        var priority = await _db.TicketPriorities.FirstOrDefaultAsync(p => p.PriorityId == model.PriorityId);
        if (priority is null)
        {
            return ServiceResult.Fail("Priority not found.");
        }

        var name = model.Name.Trim();
        if (await _db.TicketPriorities.AnyAsync(p => p.PriorityId != priority.PriorityId && p.Name == name))
        {
            return ServiceResult.Fail("A priority with this name already exists.");
        }

        // Targets must never get shorter as urgency drops: Critical <= High <= Medium <= Low.
        var others = await _db.TicketPriorities.AsNoTracking()
            .Where(p => p.PriorityId != priority.PriorityId)
            .Select(p => new { p.Level, p.ResolutionTargetHours })
            .ToListAsync();

        var hours = model.ResolutionTargetHours;
        if (others.Any(o => o.Level < priority.Level && o.ResolutionTargetHours > hours) ||
            others.Any(o => o.Level > priority.Level && o.ResolutionTargetHours < hours))
        {
            return ServiceResult.Fail(
                "Resolution targets cannot get shorter as urgency drops (Critical, High, Medium, Low). Adjust the target or change the neighbouring priority first.");
        }

        priority.Name = name;
        priority.ResolutionTargetHours = hours;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return ServiceResult.Fail("A priority with this name already exists.");
        }

        return ServiceResult.Ok(priority.PriorityId);
    }
}