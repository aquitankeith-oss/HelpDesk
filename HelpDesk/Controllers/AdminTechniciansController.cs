using System.Security.Claims;
using HelpDesk.Models;
using HelpDesk.Services;
using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class AdminTechniciansController : Controller
{
    private readonly ITechnicianAdminService _technicians;
    private readonly IUserAdminService _users;

    public AdminTechniciansController(ITechnicianAdminService technicians, IUserAdminService users)
    {
        _technicians = technicians;
        _users = users;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ---------- List ----------

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] TechnicianListFilter filter)
    {
        if (!ModelState.IsValid)
        {
            filter = new TechnicianListFilter();
            ModelState.Clear();
        }

        // Open and overdue tickets are live; "resolved" covers the last 30 days.
        var now = DateTime.UtcNow;
        IEnumerable<TechnicianWorkloadViewModel> rows =
            await _technicians.GetWorkloadAsync(now.AddDays(-30), now.AddDays(1));

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            rows = rows.Where(t =>
                t.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                t.Email.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (filter.Status == "active")
        {
            rows = rows.Where(t => t.IsActive);
        }
        else if (filter.Status == "inactive")
        {
            rows = rows.Where(t => !t.IsActive);
        }

        return View(new TechnicianListViewModel { Filter = filter, Technicians = rows.ToList() });
    }

    // ---------- Details ----------

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _technicians.GetDetailsAsync(id);
        return model is null ? NotFound() : View(model);
    }

    // ---------- Create ----------

    [HttpGet]
    public async Task<IActionResult> Create() =>
        View(new CreateTechnicianViewModel { Departments = await _users.GetDepartmentOptionsAsync() });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateTechnicianViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _users.CreateAsync(new CreateUserViewModel
            {
                FullName = model.FullName,
                Email = model.Email,
                DepartmentId = model.DepartmentId,
                Password = model.Password,
                ConfirmPassword = model.ConfirmPassword,
                Specialization = model.Specialization,
                SelectedRoles = new List<string> { RoleNames.Technician }
            });

            if (result.Succeeded)
            {
                TempData["Success"] = $"The technician account for {model.FullName.Trim()} was created.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        model.Departments = await _users.GetDepartmentOptionsAsync();
        return View(model);
    }

    // ---------- Edit ----------

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var user = await _users.GetForEditAsync(id);
        if (user is null || !user.SelectedRoles.Contains(RoleNames.Technician))
        {
            return NotFound();
        }

        var model = new EditTechnicianViewModel
        {
            Id = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            DepartmentId = user.DepartmentId,
            Specialization = user.Specialization,
            IsAvailable = user.IsAvailable,
            IsActive = user.IsActive,
            IsSelf = id == CurrentUserId
        };
        model.Departments = await _users.GetDepartmentOptionsAsync(model.DepartmentId);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditTechnicianViewModel model)
    {
        model.Id = id; // the URL decides which user, never a form field
        model.IsSelf = id == CurrentUserId;

        var user = await _users.GetForEditAsync(id);
        if (user is null || !user.SelectedRoles.Contains(RoleNames.Technician))
        {
            return NotFound();
        }

        model.Email = user.Email;

        if (ModelState.IsValid)
        {
            // Start from the stored user, so roles stay exactly as they are.
            user.FullName = model.FullName;
            user.DepartmentId = model.DepartmentId;
            user.Specialization = model.Specialization;
            user.IsAvailable = model.IsAvailable;
            user.IsActive = model.IsActive;

            var result = await _users.UpdateAsync(CurrentUserId, user);
            if (result.Succeeded)
            {
                TempData["Success"] = $"The technician account for {model.FullName.Trim()} was updated.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        model.Departments = await _users.GetDepartmentOptionsAsync(model.DepartmentId);
        return View(model);
    }

    // ---------- Activate / deactivate (from the list) ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(int id, bool isActive)
    {
        var user = await _users.GetForEditAsync(id);
        if (user is null || !user.SelectedRoles.Contains(RoleNames.Technician))
        {
            return NotFound();
        }

        user.IsActive = isActive;
        var result = await _users.UpdateAsync(CurrentUserId, user);

        if (result.Succeeded)
        {
            TempData["Success"] = $"{user.FullName} was {(isActive ? "activated" : "deactivated")}.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index));
    }
}