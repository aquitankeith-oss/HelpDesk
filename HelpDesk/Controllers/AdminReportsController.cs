using HelpDesk.Models;
using HelpDesk.Services;
using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class AdminReportsController : Controller
{
    private const int MaxRangeDays = 366;

    private readonly IAdminReportService _reports;

    public AdminReportsController(IAdminReportService reports)
    {
        _reports = reports;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] ReportFilter filter)
    {
        if (!ModelState.IsValid)
        {
            filter = new ReportFilter();
            ModelState.Clear();
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var to = filter.To ?? today;
        var from = filter.From ?? to.AddDays(-29);
        string? notice = null;

        if (from > to)
        {
            (from, to) = (to, from);
            notice = "The start date was after the end date, so the two were swapped.";
        }

        if (to.DayNumber - from.DayNumber + 1 > MaxRangeDays)
        {
            from = to.AddDays(-(MaxRangeDays - 1));
            notice = $"Reports cover at most {MaxRangeDays} days. The start date was moved to {from:yyyy-MM-dd}.";
        }

        var model = await _reports.GetReportAsync(from, to);
        model.Notice = notice;
        return View(model);
    }
}