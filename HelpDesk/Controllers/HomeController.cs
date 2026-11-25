using System.Diagnostics;
using HelpDesk.Models;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        // Signed-in employees go straight to their dashboard.
        if (User.Identity?.IsAuthenticated == true &&
            !User.IsInRole(RoleNames.Technician) && !User.IsInRole(RoleNames.Administrator))
        {
            return RedirectToAction("Index", "Dashboard");
        }

        return View();
    }

    public IActionResult About() => View();

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}