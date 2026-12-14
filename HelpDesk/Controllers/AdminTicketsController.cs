using System.Security.Claims;
using HelpDesk.Models;
using HelpDesk.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class AdminTicketsController : Controller
{
    private readonly IStaffTicketService _staff;

    public AdminTicketsController(IStaffTicketService staff)
    {
        _staff = staff;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Deleted() => View(await _staff.GetDeletedTicketsAsync());

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _staff.GetDeletedTicketAsync(id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(int id)
    {
        var result = await _staff.RestoreTicketAsync(CurrentUserId, id);

        if (result.Succeeded)
        {
            TempData["Success"] = $"Ticket HD-{id:D6} was restored.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Deleted));
    }
}