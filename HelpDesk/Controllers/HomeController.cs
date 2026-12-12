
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
        if (User.Identity?.IsAuthenticated == true)
        {
            if (User.IsInRole(RoleNames.Administrator))
            {
                return RedirectToAction(
                    "Index", "AdminDashboard");
            }

            if (User.IsInRole(RoleNames.Technician))
            {
                return RedirectToAction(
                    "Dashboard", "Staff");
            }

            return RedirectToAction(
                "Index", "Dashboard");
        }

        return View();
    }

    public IActionResult About() => Redirect($"{Url.Action(nameof(Index))}#about");

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id
                ?? HttpContext.TraceIdentifier
        });
    }
}
