using System.Security.Claims;
using HelpDesk.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Controllers;

[Authorize(Roles = HelpDesk.Models.RoleNames.Employee)]
public class DashboardController : Controller
{
    private readonly ITicketService _tickets;

    public DashboardController(ITicketService tickets)
    {
        _tickets = tickets;
    }

    // The user ID always comes from the login cookie, so the dashboard can only ever show your own tickets.
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Index() => View(await _tickets.GetDashboardAsync(CurrentUserId));
}