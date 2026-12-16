using System.Security.Claims;
using HelpDesk.Services;
using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace HelpDesk.Controllers;

[Authorize(Roles = HelpDesk.Models.RoleNames.Employee + "," + HelpDesk.Models.RoleNames.Technician + "," + HelpDesk.Models.RoleNames.Administrator)]
public class TicketsController : Controller
{
    private readonly ITicketService _tickets;
    private readonly IAiAssistantService _ai;

    public TicketsController(ITicketService tickets, IAiAssistantService ai)
    {
        _tickets = tickets;
        _ai = ai;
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
        var model = new CreateTicketViewModel { PriorityId = Models.PriorityIds.Medium };
        await LoadOptionsAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateTicketViewModel model)
    {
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

    // ---------- Optional AI assistance (does not create or update tickets) ----------

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("ai-assistant")]
    public async Task<IActionResult> AiImproveDescription([FromForm] AiTicketInput model, CancellationToken cancellationToken)
    {
        Response.Headers["Cache-Control"] = "no-store";
        if (!ModelState.IsValid)
            return BadRequest(new { success = false, message = "Enter a valid title and description first." });

        if (!_ai.IsAvailable)
            return StatusCode(503, new { success = false, message = "AI assistance is unavailable. You can still submit your ticket normally." });

        var result = await _ai.ImproveTicketDescriptionAsync(model.Title, model.Description, cancellationToken);
        if (result is null)
            return StatusCode(503, new { success = false, message = "The description suggestion could not be generated. Please continue without AI." });

        return Json(new
        {
            success = true,
            result.ImprovedDescription,
            result.MissingDetails
        });
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("ai-assistant")]
    public async Task<IActionResult> AiClassify([FromForm] AiTicketInput model, CancellationToken cancellationToken)
    {
        Response.Headers["Cache-Control"] = "no-store";
        if (!ModelState.IsValid)
            return BadRequest(new { success = false, message = "Enter a valid title and problem description first." });

        if (!_ai.IsAvailable)
            return StatusCode(503, new { success = false, message = "AI assistance is unavailable. You can still submit your ticket normally." });

        var categories = (await _tickets.GetCategoryOptionsAsync())
            .Select(x => new AiCategoryOption { Id = int.Parse(x.Value!), Name = x.Text! })
            .ToList();
        var priorities = (await _tickets.GetPriorityOptionsAsync())
            .Select(x => new AiPriorityOption { Id = int.Parse(x.Value!), Name = x.Text! })
            .ToList();

        var result = await _ai.ClassifyTicketAsync(
            model.Title, model.Description, categories, priorities, cancellationToken);

        if (result is null)
            return StatusCode(503, new { success = false, message = "AI suggestions could not be generated. Please continue without AI." });

        var category = categories.FirstOrDefault(x => string.Equals(x.Name, result.CategoryName, StringComparison.OrdinalIgnoreCase));
        var priority = priorities.FirstOrDefault(x => string.Equals(x.Name, result.PriorityName, StringComparison.OrdinalIgnoreCase));
        if (category is null || priority is null)
            return StatusCode(503, new { success = false, message = "AI returned an invalid classification. Please choose the values yourself." });

        return Json(new
        {
            success = true,
            categoryId = category.Id,
            categoryName = category.Name,
            priorityId = priority.Id,
            priorityName = priority.Name,
            result.Summary,
            result.Keywords
        });
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("ai-assistant")]
    public async Task<IActionResult> AiTroubleshooting([FromForm] AiTicketInput model, CancellationToken cancellationToken)
    {
        Response.Headers["Cache-Control"] = "no-store";
        if (!ModelState.IsValid)
            return BadRequest(new { success = false, message = "Enter a valid title and problem description first." });

        if (!_ai.IsAvailable)
            return StatusCode(503, new { success = false, message = "AI assistance is unavailable. You can still submit your ticket normally." });

        var selectedCategory = model.CategoryId is int categoryId
            ? (await _tickets.GetCategoryOptionsAsync()).FirstOrDefault(x => x.Value == categoryId.ToString())?.Text
            : null;

        var result = await _ai.GetTroubleshootingAsync(
            model.Title, model.Description, selectedCategory ?? "Not yet selected", Array.Empty<string>(), cancellationToken);

        if (result is null)
            return StatusCode(503, new { success = false, message = "AI troubleshooting is unavailable. You can still submit your ticket normally." });

        return Json(new { success = true, result.PossibleCauses, result.RecommendedSteps, result.Precautions, result.InformationToProvide });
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