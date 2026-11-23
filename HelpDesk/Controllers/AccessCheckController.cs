using HelpDesk.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Controllers;

// TEMPORARY: proves authentication and role checks work. Delete later.
public class AccessCheckController : Controller
{
    [Authorize]
    public IActionResult Any() => Content($"Access granted (any signed-in user): {User.Identity?.Name}");

    [Authorize(Roles = RoleNames.Technician + "," + RoleNames.Administrator)]
    public IActionResult Technician() => Content($"Access granted (technician or admin): {User.Identity?.Name}");

    [Authorize(Roles = RoleNames.Administrator)]
    public IActionResult Admin() => Content($"Access granted (administrator): {User.Identity?.Name}");
}