using System.Security.Claims;
using HelpDesk.Services;
using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Controllers;

[Authorize(Roles = HelpDesk.Models.RoleNames.Employee + "," + HelpDesk.Models.RoleNames.Technician)]
public class TicketsController : Controller
{
    public override void OnActionExecuting(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context)
    {
        if (User.IsInRole(HelpDesk.Models.RoleNames.Administrator))
            context.Result = Forbid();
        base.OnActionExecuting(context);
    }

    private readonly ITicketService _tickets;

    public TicketsController(ITicketService tickets)
    {
        _tickets = tickets;
    }

    // The user ID always comes from the login cookie, never from the form or URL.
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private bool IsAjaxRequest() => Request.Headers["X-Requested-With"] == "XMLHttpRequest";

    // ---------- My tickets (list + AJAX) ----------

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] TicketListFilter filter)
    {
        if (!ModelState.IsValid)
        {
            // Bad query string (for example a 500-character search): fall back to defaults.
            filter = new TicketListFilter();
            ModelState.Clear();
        }

        var (items, total) = await _tickets.GetMyTicketsAsync(CurrentUserId, filter);

        var model = new TicketListViewModel
        {
            Filter = filter,
            Tickets = items,
            TotalCount = total,
            Statuses = await _tickets.GetStatusOptionsAsync(),
            Categories = await _tickets.GetCategoryOptionsAsync(),
            Priorities = await _tickets.GetPriorityOptionsAsync()
        };

        // AJAX requests get only the table fragment; normal requests get the whole page.
        if (IsAjaxRequest())
        {
            Response.Headers["X-Ticket-Fragment"] = "1";
            Response.Headers["Cache-Control"] = "no-store";
            return PartialView("_TicketList", model);
        }
        return View(model);
    }

    // ---------- Details ----------

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _tickets.GetMyTicketDetailsAsync(CurrentUserId, id);
        return model is null ? NotFound() : View(model);
    }

    // ---------- Create ----------

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        if (User.IsInRole(HelpDesk.Models.RoleNames.Technician)) return Forbid();

        var model = new CreateTicketViewModel { PriorityId = Models.PriorityIds.Medium };
        await LoadOptionsAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateTicketViewModel model)
    {
        if (User.IsInRole(HelpDesk.Models.RoleNames.Technician)) return Forbid();

        if (ModelState.IsValid)
        {
            var result = await _tickets.CreateTicketAsync(CurrentUserId, model);
            if (result.Succeeded)
            {
                TempData["Success"] = $"Ticket HD-{result.Id:D6} was submitted. IT will review it shortly.";
                return RedirectToAction(nameof(Details), new { id = result.Id });
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        await LoadOptionsAsync(model);
        return View(model);
    }

    // ---------- Edit ----------

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var details = await _tickets.GetMyTicketDetailsAsync(CurrentUserId, id);
        if (details is null)
        {
            return NotFound();
        }

        if (!details.CanEdit)
        {
            TempData["Error"] = "This ticket can no longer be edited because IT has started working on it.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var model = new EditTicketViewModel
        {
            TicketId = details.TicketId,
            Title = details.Title,
            Description = details.Description,
            CategoryId = details.CategoryId,
            PriorityId = details.PriorityId
        };

        await LoadOptionsAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditTicketViewModel model)
    {
        model.TicketId = id; // the URL decides which ticket, never a hidden form field

        if (ModelState.IsValid)
        {
            var result = await _tickets.UpdateTicketAsync(CurrentUserId, model);
            if (result.Succeeded)
            {
                TempData["Success"] = "Your ticket was updated.";
                return RedirectToAction(nameof(Details), new { id });
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        await LoadOptionsAsync(model);
        return View(model);
    }

    // ---------- Cancel ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _tickets.CancelTicketAsync(CurrentUserId, id);

        if (result.Succeeded)
        {
            TempData["Success"] = "Your ticket was cancelled.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- Comment ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddComment(int id, [Bind(Prefix = "NewComment")] AddCommentViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please enter a comment between 2 and 2000 characters.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await _tickets.AddCommentAsync(CurrentUserId, id, model.Message);

        if (result.Succeeded)
        {
            TempData["Success"] = "Your comment was added.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RespondToInformationRequest(int id, int requestId, [Bind(Prefix = "NewComment")] AddCommentViewModel model)
    {
        if (!ModelState.IsValid || requestId <= 0)
        {
            TempData["Error"] = "Please enter a response between 2 and 2000 characters.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var result = await _tickets.AddCommentAsync(CurrentUserId, id, model.Message, requestId);
        if (result.Succeeded)
            TempData["Success"] = "Your response was sent to IT Support. Your ticket is back in progress.";
        else
            TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- Confirm / reopen after resolution ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmResolution(int id)
    {
        var result = await _tickets.ConfirmResolutionAsync(CurrentUserId, id);

        if (result.Succeeded)
        {
            TempData["Success"] = "Thank you. The ticket is now closed.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reopen(int id, string? message)
    {
        var result = await _tickets.ReopenAsync(CurrentUserId, id, message);

        if (result.Succeeded)
        {
            TempData["Success"] = "Your ticket was reopened and sent back to IT.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- Helpers ----------

    private async Task LoadOptionsAsync(CreateTicketViewModel model)
    {
        model.Categories = await _tickets.GetCategoryOptionsAsync();
        model.Priorities = await _tickets.GetPriorityOptionsAsync();
    }
}