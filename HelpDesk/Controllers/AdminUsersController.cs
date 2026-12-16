using System.Security.Claims;
using HelpDesk.Models;
using HelpDesk.Services;
using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class AdminUsersController : Controller
{
    private readonly IUserAdminService _users;
    private readonly ITechnicianAdminService _technicians;

    public AdminUsersController(IUserAdminService users, ITechnicianAdminService technicians)
    {
        _users = users;
        _technicians = technicians;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] UserListFilter filter)
    {
        if (!ModelState.IsValid)
        {
            filter = new UserListFilter();
            ModelState.Clear();
        }

        filter.SortBy = filter.SortBy?.ToLowerInvariant() switch
        {
            "email" => "email",
            "department" => "department",
            "role" => "role",
            "status" => "status",
            "lastlogin" => "lastlogin",
            _ => "name"
        };
        filter.SortDirection = string.Equals(filter.SortDirection, "desc", StringComparison.OrdinalIgnoreCase) ? "desc" : "asc";

        var (items, total) = await _users.GetUsersAsync(filter, CurrentUserId);
        return View(new UserListViewModel { Filter = filter, Users = items, TotalCount = total });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, int ticketPage = 1, int workloadPage = 1, string? tab = null)
    {
        var model = await _users.GetDetailsAsync(id, ticketPage);
        if (model is null)
        {
            return NotFound();
        }

        model.IsSelf = id == CurrentUserId;

        // Keep technician workload on the same user details page.
        if (model.IsTechnician)
        {
            var workload = await _technicians.GetDetailsAsync(id);
            if (workload is not null)
            {
                model.TechnicianMemberSince = workload.MemberSince;
                model.TotalAssignedTickets = workload.TotalAssigned;
                model.ResolutionsRecorded = workload.ResolutionsRecorded;
                model.OpenAssignedTickets = workload.OpenTickets.Count;
                model.OverdueAssignedTickets = workload.OverdueCount;

                // Only one page of the workload table is rendered at a time.
                model.WorkloadPage = Math.Clamp(workloadPage, 1, model.WorkloadTotalPages);
                model.RecentAssignedTickets = workload.OpenTickets
                    .Skip((model.WorkloadPage - 1) * UserDetailsViewModel.WorkloadPageSize)
                    .Take(UserDetailsViewModel.WorkloadPageSize)
                    .ToList();
                model.ActiveTab = string.Equals(tab, "workload", StringComparison.OrdinalIgnoreCase) ? "workload" : "submitted";
            }
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new CreateUserViewModel { SelectedRole = RoleNames.Employee };
        model.Departments = await _users.GetDepartmentOptionsAsync();
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _users.CreateAsync(model);
            if (result.Succeeded)
            {
                TempData["Success"] = $"The account for {model.FullName.Trim()} was created.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        model.Departments = await _users.GetDepartmentOptionsAsync();
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _users.GetForEditAsync(id);
        if (model is null)
        {
            return NotFound();
        }

        model.IsSelf = id == CurrentUserId;
        model.Departments = await _users.GetDepartmentOptionsAsync(model.DepartmentId);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditUserViewModel model)
    {
        model.Id = id; // the URL decides which user, never a form field
        model.IsSelf = id == CurrentUserId;

        if (ModelState.IsValid)
        {
            var result = await _users.UpdateAsync(CurrentUserId, model);
            if (result.Succeeded)
            {
                TempData["Success"] = $"The account for {model.FullName.Trim()} was updated.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        model.Departments = await _users.GetDepartmentOptionsAsync(model.DepartmentId);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ResetPassword(int id)
    {
        var name = await _users.GetFullNameAsync(id);
        if (name is null)
        {
            return NotFound();
        }

        return View(new ResetPasswordViewModel { UserId = id, FullName = name });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(int id, ResetPasswordViewModel model)
    {
        model.UserId = id;

        var name = await _users.GetFullNameAsync(id);
        if (name is null)
        {
            return NotFound();
        }

        model.FullName = name;

        if (ModelState.IsValid)
        {
            var result = await _users.ResetPasswordAsync(id, model.NewPassword);
            if (result.Succeeded)
            {
                TempData["Success"] = $"The password for {name} was reset. Ask them to change it after logging in.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        return View(model);
    }
}