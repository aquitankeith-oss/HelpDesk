using HelpDesk.Models;
using HelpDesk.Services;
using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class AdminCategoriesController : Controller
{
    private readonly ICategoryService _categories;

    public AdminCategoriesController(ICategoryService categories)
    {
        _categories = categories;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? status, string? ticketActivity, string? sortBy = "name", string? sortDirection = "asc", int page = 1)
    {
        sortBy = sortBy?.ToLowerInvariant() switch
        {
            "tickets" => "tickets",
            "status" => "status",
            _ => "name"
        };
        sortDirection = string.Equals(sortDirection, "desc", StringComparison.OrdinalIgnoreCase) ? "desc" : "asc";

        var categories = await _categories.GetAllAsync();

        var filtered = categories.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(category =>
                category.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (category.Description?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (category.IsActive ? "active" : "inactive").Contains(term, StringComparison.OrdinalIgnoreCase) ||
                category.TicketCount.ToString().Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (string.Equals(status, "active", StringComparison.OrdinalIgnoreCase))
            filtered = filtered.Where(category => category.IsActive);
        else if (string.Equals(status, "inactive", StringComparison.OrdinalIgnoreCase))
            filtered = filtered.Where(category => !category.IsActive);

        if (string.Equals(ticketActivity, "with", StringComparison.OrdinalIgnoreCase))
            filtered = filtered.Where(category => category.TicketCount > 0);
        else if (string.Equals(ticketActivity, "without", StringComparison.OrdinalIgnoreCase))
            filtered = filtered.Where(category => category.TicketCount == 0);

        filtered = (sortBy, sortDirection) switch
        {
            ("tickets", "desc") => filtered.OrderByDescending(category => category.TicketCount).ThenBy(category => category.CategoryId),
            ("tickets", _) => filtered.OrderBy(category => category.TicketCount).ThenBy(category => category.CategoryId),
            ("status", "desc") => filtered.OrderByDescending(category => category.IsActive ? 0 : 1).ThenBy(category => category.Name),
            ("status", _) => filtered.OrderBy(category => category.IsActive ? 0 : 1).ThenBy(category => category.Name),
            ("name", "desc") => filtered.OrderByDescending(category => category.Name).ThenBy(category => category.CategoryId),
            _ => filtered.OrderBy(category => category.Name).ThenBy(category => category.CategoryId)
        };

        var totalResults = filtered.Count();
        const int pageSize = 10;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalResults / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);
        var results = filtered.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        ViewBag.ResultCount = totalResults;
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.PageSize = pageSize;
        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.TicketActivity = ticketActivity;
        ViewBag.SortBy = sortBy;
        ViewBag.SortDirection = sortDirection;

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            Response.Headers["X-Category-Fragment"] = "1";
            Response.Headers["Cache-Control"] = "no-store";
            return PartialView("_CategoryResults", results);
        }

        ViewBag.TotalCategories = categories.Count;
        ViewBag.ActiveCategories = categories.Count(category => category.IsActive);
        ViewBag.TicketTotal = categories.Sum(category => category.TicketCount);
        return View(results);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = (await _categories.GetAllAsync()).FirstOrDefault(c => c.CategoryId == id);
        return model is null ? NotFound() : View(model);
    }

    [HttpGet]
    public IActionResult Create() => View(new CategoryFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _categories.CreateAsync(model);
            if (result.Succeeded)
            {
                TempData["Success"] = $"Category \"{model.Name.Trim()}\" was created.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(nameof(model.Name), result.Error!);
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _categories.GetAsync(id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model)
    {
        model.CategoryId = id;

        if (ModelState.IsValid)
        {
            var result = await _categories.UpdateAsync(model);
            if (result.Succeeded)
            {
                TempData["Success"] = "The category was updated.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _categories.DeleteAsync(id);

        if (result.Succeeded)
        {
            TempData["Success"] = "The category was deleted.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index));
    }
}