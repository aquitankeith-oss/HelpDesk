using HelpDesk.Models;
using HelpDesk.Services;
using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class AdminPrioritiesController : Controller
{
    private readonly IPriorityService _priorities;

    public AdminPrioritiesController(IPriorityService priorities)
    {
        _priorities = priorities;
    }

    [HttpGet]
    public async Task<IActionResult> Index() => View(await _priorities.GetAllAsync());

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _priorities.GetAsync(id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PriorityFormViewModel model)
    {
        // The URL decides which priority. The level always comes from the database.
        var current = await _priorities.GetAsync(id);
        if (current is null)
        {
            return NotFound();
        }

        model.PriorityId = id;
        model.Level = current.Level;

        if (ModelState.IsValid)
        {
            var result = await _priorities.UpdateAsync(model);
            if (result.Succeeded)
            {
                TempData["Success"] = $"The {model.Name.Trim()} priority was updated.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        return View(model);
    }
}