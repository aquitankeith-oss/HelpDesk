using HelpDesk.Data;
using HelpDesk.Models;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text;

namespace HelpDesk.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class AdminDashboardController(ApplicationDbContext db) : Controller
{
    private static int Period(int days) => days is 7 or 30 or 90 ? days : 30;
    private static DateTime LocalDay => DateTime.UtcNow.AddHours(8).Date;
    private IQueryable<SupportTicket> Tickets => db.SupportTickets.AsNoTracking().Where(t => !t.IsDeleted);

    [HttpGet]
    public async Task<IActionResult> Index(int days = 30)
    {
        days = Period(days);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        ViewBag.AdminName = int.TryParse(userId, out int parsedUserId)
            ? await db.Users.AsNoTracking()
                .Where(u => u.Id == parsedUserId)
                .Select(u => u.FullName)
                .FirstOrDefaultAsync() ?? "Administrator"
            : "Administrator";

        var today = LocalDay;
        var start = today.AddDays(1 - days).AddHours(-8);
        var end = today.AddDays(1).AddHours(-8);
        var rows = await Tickets.Where(t => t.CreatedAt >= start && t.CreatedAt < end)
            .Select(t => new { t.TicketId, t.Title, t.CreatedAt, t.ResolvedAt, t.StatusId,
                Status = t.StatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : t.Status.Name,
                Category = t.Category.Name, Priority = t.Priority.Name, PriorityLevel = t.Priority.Level,
                RequesterName = t.Requester.FullName, DepartmentName = t.Requester.Department.Name,
                TechnicianName = t.Assignments.Where(a => a.UnassignedAt == null || t.StatusId == TicketStatusIds.Closed)
                    .OrderByDescending(a => a.UnassignedAt == null)
                    .ThenByDescending(a => a.AssignedAt)
                    .ThenByDescending(a => a.AssignmentId)
                    .Select(a => a.Technician.User.FullName).FirstOrDefault(),
                Assigned = t.Assignments.Any(a => a.UnassignedAt == null) }).ToListAsync();
        var resolved = rows.Where(t => t.StatusId is TicketStatusIds.Resolved or TicketStatusIds.Closed).ToList();
        var timed = resolved.Where(t => t.ResolvedAt.HasValue).ToList();
        ViewBag.Days = days;
        ViewBag.TotalTickets = rows.Count;
        ViewBag.UnassignedTickets = rows.Count(t => t.StatusId == TicketStatusIds.New && !t.Assigned);
        ViewBag.InProgressTickets = rows.Count(t => t.StatusId == TicketStatusIds.InProgress);
        ViewBag.ResolvedTickets = resolved.Count;
        ViewBag.ResolutionRate = rows.Count == 0 ? "—" : $"{100.0 * resolved.Count / rows.Count:0.0}%";
        ViewBag.AverageHours = timed.Count == 0 ? "—" : $"{timed.Average(t => (t.ResolvedAt!.Value - t.CreatedAt).TotalHours):0.0} h";
        var resolutionDates = await Tickets.Where(t => t.ResolvedAt >= start && t.ResolvedAt < end).Select(t => t.ResolvedAt).ToListAsync();
        var dates = Enumerable.Range(0, days).Select(i => today.AddDays(i + 1 - days)).ToArray();
        ViewBag.ChartData = new {
            labels = dates.Select(d => d.ToString("MMM d", CultureInfo.InvariantCulture)),
            submitted = dates.Select(d => rows.Count(t => t.CreatedAt.AddHours(8).Date == d)),
            resolved = dates.Select(d => resolutionDates.Count(t => t!.Value.AddHours(8).Date == d)),
            statuses = rows.GroupBy(t => t.Status).Select(g => new { label = g.Key, count = g.Count() }),
            priorities = rows.GroupBy(t => t.Priority).Select(g => new { label = g.Key, count = g.Count() }),
            categories = rows.GroupBy(t => t.Category).OrderByDescending(g => g.Count()).Select(g => new { label = g.Key, count = g.Count() })
        };
        var technicians = await db.TechnicianProfiles.AsNoTracking().Select(t => new { t.UserId, t.User.FullName }).ToListAsync();
        var active = await db.TicketAssignments.AsNoTracking().Where(a => a.UnassignedAt == null && !a.Ticket.IsDeleted && a.Ticket.StatusId != TicketStatusIds.Resolved && a.Ticket.StatusId != TicketStatusIds.Closed && a.Ticket.StatusId != TicketStatusIds.Cancelled).Select(a => a.TechnicianId).ToListAsync();
        ViewBag.Workload = technicians.Select(t => new[] { t.FullName, active.Count(id => id == t.UserId).ToString() }).OrderByDescending(t => int.Parse(t[1])).ToList();
        ViewBag.Recent = rows.OrderByDescending(t => t.CreatedAt).Take(8).Select(t => new
        {
            t.TicketId, TicketNumber = $"HD-{t.TicketId:D6}", t.Title, t.RequesterName, t.DepartmentName,
            t.Category, t.Priority, t.PriorityLevel, t.StatusId, t.Status, t.TechnicianName, t.CreatedAt
        }).ToList();
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Export(int days = 30)
    {
        days = Period(days);
        var end = LocalDay.AddDays(1).AddHours(-8);
        var start = end.AddDays(-days);
        var rows = await Tickets.Where(t => t.CreatedAt >= start && t.CreatedAt < end).OrderByDescending(t => t.CreatedAt)
            .Select(t => new { t.TicketId, t.Title, Category = t.Category.Name, Status = t.StatusId == TicketStatusIds.WaitingForUser ? "Awaiting User Response" : t.Status.Name, t.CreatedAt, t.ResolvedAt }).ToListAsync();
        var csv = new StringBuilder("Ticket,Title,Category,Status,Created (PHT),Resolved (PHT)\r\n");
        foreach (var t in rows)
            csv.AppendLine(string.Join(",", Cell($"HD-{t.TicketId:D6}"), Cell(t.Title), Cell(t.Category), Cell(t.Status), Cell(t.CreatedAt.AddHours(8).ToString("yyyy-MM-dd HH:mm")), Cell(t.ResolvedAt?.AddHours(8).ToString("yyyy-MM-dd HH:mm") ?? "")));
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(), "text/csv", $"HelpDesk-{days}-days.csv");
    }
    private static string Cell(string value)
    {
        if (value.Length > 0 && "=+-@\t\r\n".Contains(value.TrimStart(' ').FirstOrDefault())) value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
