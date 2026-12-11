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

    public AdminUsersController(IUserAdminService users)
    {
        _users = users;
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

        var (items, total) = await _users.GetUsersAsync(filter);
        return View(new UserListViewModel { Filter = filter, Users = items, TotalCount = total });
    }

    // ---------- Details ----------

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _users.GetDetailsAsync(id);
        if (model is null)
        {
            return NotFound();
        }

        model.IsSelf = id == CurrentUserId;
        return View(model);
    }

    // ---------- Create ----------

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new CreateUserViewModel { SelectedRoles = new List<string> { RoleNames.Employee } };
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

    // ---------- Edit ----------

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

    // ---------- Reset password ----------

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