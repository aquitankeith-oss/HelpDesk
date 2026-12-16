using System.Security.Claims;
using HelpDesk.Models;
using HelpDesk.Services;
using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace HelpDesk.Controllers;

[Authorize(Roles = RoleNames.Technician + "," + RoleNames.Administrator)]
public class StaffController : Controller
{
    private readonly IStaffTicketService _staff;
    private readonly ITicketService _tickets;
    private readonly IAiAssistantService _ai;

    public StaffController(IStaffTicketService staff, ITicketService tickets, IAiAssistantService ai)
    {
        _staff = staff;
        _tickets = tickets;
        _ai = ai;
    }

    // The user ID and admin flag always come from the login cookie, never from the request.
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private bool IsAdmin => User.IsInRole(RoleNames.Administrator);
    private bool IsAjaxRequest() => Request.Headers["X-Requested-With"] == "XMLHttpRequest";

    // ---------- Lists (AJAX search and filters, same pattern as My Tickets) ----------

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] StaffTicketFilter filter)
    {
        if (!ModelState.IsValid)
        {
            filter = new StaffTicketFilter();
            ModelState.Clear();
        }

        if (IsAdmin &&
    (!Request.Query.ContainsKey("View") ||
     filter.View == StaffListView.Mine))
        {
            filter.View = StaffListView.All;
        }

        if (!IsAdmin && !Request.Query.ContainsKey("View"))
        {
            filter.View = StaffListView.Mine;
        }

        if (!IsAdmin && filter.View == StaffListView.All) return Forbid();

        var (items, total) = await _staff.GetTicketsAsync(CurrentUserId, IsAdmin, filter);
        var counts = await _staff.GetCountsAsync(CurrentUserId);

        var model = new StaffTicketListViewModel
        {
            Filter = filter,
            Tickets = items,
            TotalCount = total,
            QueueCount = counts.Queue,
            MineCount = counts.Mine,
            IsAdmin = IsAdmin,
            Statuses = await _tickets.GetStatusOptionsAsync(),
            Categories = await _tickets.GetCategoryOptionsAsync(),
            Priorities = await _tickets.GetPriorityOptionsAsync()
        };

        if (IsAjaxRequest())
        {
            Response.Headers["X-Ticket-Fragment"] = "1";
            Response.Headers["Cache-Control"] = "no-store";
            return PartialView("_StaffTicketList", model);
        }
        return View(model);
    }

    // ---------- Technician dashboard (technicians only) ----------

    [HttpGet, Authorize(Roles = RoleNames.Technician)]
    public async Task<IActionResult> Dashboard() =>
        View(await _staff.GetTechnicianDashboardAsync(CurrentUserId));

    // ---------- Details ----------

    [HttpGet]
    public async Task<IActionResult> Details(int id, StaffListView view = StaffListView.Queue)
    {
        var model = await _staff.GetDetailsAsync(CurrentUserId, IsAdmin, id);
        if (model is null)
        {
            return NotFound();
        }

        ViewBag.ReturnView = view == StaffListView.Mine || view == StaffListView.All ? view : StaffListView.Queue;
        model.Categories = await _tickets.GetCategoryOptionsAsync();
        model.Priorities = await _tickets.GetPriorityOptionsAsync();

        if (model.CanAssign)
        {
            model.Technicians = await _staff.GetTechnicianOptionsAsync(model.Assign.TechnicianId);
        }

        return View(model);
    }

    // ---------- Optional AI troubleshooting assistance ----------

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("ai-assistant")]
    public async Task<IActionResult> AiAssist(int id, CancellationToken cancellationToken)
    {
        Response.Headers["Cache-Control"] = "no-store";
        if (!_ai.IsAvailable)
            return StatusCode(503, new { success = false, message = "AI assistance is unavailable. The normal ticket workflow is unaffected." });

        var ticket = await _staff.GetDetailsAsync(CurrentUserId, IsAdmin, id);
        if (ticket is null)
            return NotFound();

        // Only staff who can currently work on this ticket may request its AI guidance.
        if (!ticket.CanWork)
            return Forbid();

        var previousSteps = ticket.Timeline
            .Where(item => item.IsInternal && !string.IsNullOrWhiteSpace(item.Message))
            .Select(item => item.Message!)
            .TakeLast(5)
            .ToList();

        var result = await _ai.GetTroubleshootingAsync(
            ticket.Title, ticket.Description, ticket.CategoryName, previousSteps, cancellationToken);

        if (result is null)
            return StatusCode(503, new { success = false, message = "AI recommendations could not be generated. Continue using the existing ticket tools." });

        return Json(new
        {
            success = true,
            result.PossibleCauses,
            result.RecommendedSteps,
            result.VerificationChecks,
            result.Precautions,
            result.InformationToProvide,
            result.EscalationGuidance
        });
    }

    // ---------- Actions (every one is POST, anti-forgery protected, then redirects back) ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Claim(int id, StaffListView view = StaffListView.Queue) =>
        Finish(id, await _staff.ClaimAsync(CurrentUserId, id), "You claimed this ticket. Work has started.", view);

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = RoleNames.Administrator)]
    public async Task<IActionResult> Assign(int id, [Bind(Prefix = "Assign")] AssignViewModel model, StaffListView view = StaffListView.Queue)
    {
        if (!ModelState.IsValid)
        {
            return Rejected(id, view);
        }

        var result = await _staff.AssignAsync(CurrentUserId, id, model.TechnicianId, model.Note);
        return Finish(id, result, "The ticket was assigned.", view);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, int newStatusId, string? explanation, StaffListView view = StaffListView.Queue) =>
        Finish(id, await _staff.SetStatusAsync(CurrentUserId, IsAdmin, id, newStatusId, explanation), "Status updated.", view);


    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMessage(int id, [Bind(Prefix = "NewMessage")] StaffMessageViewModel model, StaffListView view = StaffListView.Queue)
    {
        if (!ModelState.IsValid)
        {
            return Rejected(id, view);
        }

        var result = await _staff.AddMessageAsync(CurrentUserId, IsAdmin, id, model.Message, model.Kind);
        var success = model.Kind == StaffMessageKind.Comment
            ? "Your message was added."
            : "The internal entry was added. The requester cannot see it.";
        return Finish(id, result, success, view);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(int id, [Bind(Prefix = "Resolve")] ResolveViewModel model, StaffListView view = StaffListView.Queue)
    {
        if (!ModelState.IsValid)
        {
            return Rejected(id, view);
        }

        var result = await _staff.ResolveAsync(CurrentUserId, IsAdmin, id, model);
        return Finish(id, result, "The ticket was marked as resolved. The requester will be asked to confirm.", view);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Classify(int id, [Bind(Prefix = "Classify")] ClassifyViewModel model, StaffListView view = StaffListView.Queue)
    {
        if (!ModelState.IsValid)
        {
            return Rejected(id, view);
        }

        var result = await _staff.UpdateClassificationAsync(CurrentUserId, IsAdmin, id, model.CategoryId, model.PriorityId);
        return Finish(id, result, "Category and priority updated.", view);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = RoleNames.Administrator)]
    public async Task<IActionResult> Close(int id, StaffListView view = StaffListView.Queue) =>
        Finish(id, await _staff.CloseAsync(CurrentUserId, id), "The ticket was closed.", view);

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = RoleNames.Administrator)]
    public async Task<IActionResult> Delete(int id, StaffListView view = StaffListView.Queue)
    {
        var result = await _staff.DeleteTicketAsync(CurrentUserId, id);

        if (result.Succeeded)
        {
            TempData["Success"] = "The ticket was deleted. You can restore it under Administration, Deleted tickets.";
            return RedirectToAction(nameof(Index), new { View = view });
        }

        TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { id, View = view });
    }

    // ---------- Helpers ----------

    private IActionResult Finish(int id, ServiceResult result, string successMessage, StaffListView view)
    {
        if (result.Succeeded)
        {
            TempData["Success"] = successMessage;
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Details), new { id, View = view });
    }

    private IActionResult Rejected(int id, StaffListView view)
    {
        TempData["Error"] = ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage)
            .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m)) ?? "Please check the form and try again.";

        return RedirectToAction(nameof(Details), new { id, View = view });
    }
}